using System.Data;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.XPath;
using System.Xml.Xsl;
using Microsoft.Data.SqlClient;
using Nhom30_QuanLyBanNoiThat.Models;

namespace Nhom30_QuanLyBanNoiThat.Services;

public class XmlTechService
{
    private readonly SqlHelper _db;
    private readonly FurnitureRepository _repo;
    private readonly IWebHostEnvironment _env;

    public static readonly string[] ExportableTables =
    [
        "SanPham", "DanhMuc", "DonHang", "NhanVien", "KhachHang", "KhuyenMai", "DanhGia"
    ];

    public XmlTechService(SqlHelper db, FurnitureRepository repo, IWebHostEnvironment env)
    {
        _db = db;
        _repo = repo;
        _env = env;
    }

    public string SchemaFolder => Path.Combine(_env.ContentRootPath, "App_Data", "Schemas");
    public string XsltFolder => Path.Combine(_env.ContentRootPath, "App_Data", "Xslt");
    public string SamplesFolder => Path.Combine(_env.ContentRootPath, "App_Data", "Samples");

    public async Task<string> ExportTableXmlAsync(string tableName)
    {
        if (!ExportableTables.Contains(tableName))
            throw new ArgumentException($"Bảng '{tableName}' không hỗ trợ xuất XML.");

        var rawXml = await _db.ExecuteProcForXmlAsync("dbo.sp_XuatDuLieuXML",
            new SqlParameter("@TenBang", tableName));

        if (string.IsNullOrWhiteSpace(rawXml))
        {
            var rootName = tableName switch
            {
                "DanhMuc" => "categories",
                "SanPham" => "furnitures",
                "NhanVien" => "staffs",
                "KhachHang" => "customers",
                "DonHang" => "orders",
                "DanhGia" => "comments",
                "KhuyenMai" => "vouchers",
                _ => "data"
            };
            rawXml = $"<{rootName} />";
        }

        var doc = XDocument.Parse(rawXml);
        doc.Declaration = new XDeclaration("1.0", "utf-8", "yes");
        return doc.Declaration + Environment.NewLine + doc.ToString(SaveOptions.None);
    }

    public async Task<string> ExportOrderInvoiceXmlAsync(int orderId)
    {
        var order = await _repo.GetOrderWithDetailsAsync(orderId)
            ?? throw new KeyNotFoundException($"Không tìm thấy đơn hàng #{orderId}");

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("invoice",
                new XAttribute("id", order.MaDonHang),
                new XAttribute("status", order.TrangThaiDon),
                new XAttribute("statusLabel", OrderStatusHelper.GetLabel(order.TrangThaiDon)),
                new XElement("createdAt", order.NgayTao.ToString("yyyy-MM-ddTHH:mm:ss")),
                new XElement("customer",
                    new XAttribute("id", order.MaKhachHang),
                    new XElement("accountName", order.TenKhachHang ?? ""),
                    new XElement("receiverName", order.TenNguoiNhan),
                    new XElement("phone", order.SdtNguoiNhan),
                    new XElement("address", order.DiaChiGiaoHang)
                ),
                new XElement("shipper", order.TenNhanVienGiao ?? "Chưa phân công"),
                new XElement("voucher", order.MaCode ?? "Không áp dụng"),
                new XElement("items",
                    order.ChiTiets.Select(ct =>
                        new XElement("item",
                            new XAttribute("MaSanPham", ct.MaSanPham),
                            new XElement("TenSanPham", ct.TenSanPham ?? ""),
                            new XElement("SoLuong", ct.SoLuong),
                            new XElement("DonGia", ct.DonGia.ToString(CultureInfo.InvariantCulture)),
                            new XElement("ThanhTien", ct.ThanhTien.ToString(CultureInfo.InvariantCulture))
                        )
                    )
                ),
                new XElement("totalAmount", order.TongTien.ToString(CultureInfo.InvariantCulture))
            )
        );

        return doc.Declaration + Environment.NewLine + doc.ToString();
    }

    public (bool IsValid, List<string> Errors) ValidateXmlWithXsd(string xmlContent, string schemaFileName)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            errors.Add("Nội dung XML trống.");
            return (false, errors);
        }

        var schemaPath = Path.Combine(SchemaFolder, schemaFileName);
        if (!File.Exists(schemaPath))
        {
            errors.Add($"Không tìm thấy file XSD: {schemaFileName}");
            return (false, errors);
        }

        try
        {
            var schemas = new XmlSchemaSet();
            schemas.Add(null, schemaPath);

            var settings = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
                Schemas = schemas,
                DtdProcessing = DtdProcessing.Prohibit
            };
            settings.ValidationEventHandler += (_, args) =>
            {
                errors.Add($"[{args.Severity}] Dòng {args.Exception?.LineNumber}, cột {args.Exception?.LinePosition}: {args.Message}");
            };

            using var sr = new StringReader(xmlContent);
            using var reader = XmlReader.Create(sr, settings);
            while (reader.Read()) { }
        }
        catch (XmlException ex)
        {
            errors.Add($"Lỗi cú pháp XML (dòng {ex.LineNumber}, cột {ex.LinePosition}): {ex.Message}");
        }
        catch (Exception ex)
        {
            errors.Add($"Lỗi xác thực XSD: {ex.Message}");
        }

        return (errors.Count == 0, errors);
    }

    public string TransformXmlWithXslt(string xmlContent, string xsltFileName)
    {
        var xsltPath = Path.Combine(XsltFolder, xsltFileName);
        if (!File.Exists(xsltPath))
            throw new FileNotFoundException($"Không tìm thấy file XSLT: {xsltFileName}");

        var xslt = new XslCompiledTransform();
        xslt.Load(xsltPath);

        using var xmlReader = XmlReader.Create(new StringReader(xmlContent), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        using var sw = new StringWriter();
        using var htmlWriter = XmlWriter.Create(sw, xslt.OutputSettings);
        xslt.Transform(xmlReader, null, htmlWriter);
        return sw.ToString();
    }

    public (string ResultXml, int MatchCount, string? Error) SearchXmlWithXPath(string xmlContent, string xpath)
    {
        if (string.IsNullOrWhiteSpace(xpath))
            return (xmlContent, 0, null);

        try
        {
            var doc = XDocument.Parse(xmlContent);
            var nav = doc.CreateNavigator();
            var eval = nav.Evaluate(xpath);

            if (eval is XPathNodeIterator it)
            {
                var matched = new List<XElement>();
                while (it.MoveNext())
                {
                    if (it.Current is not null)
                    {
                        if (it.Current.NodeType == XPathNodeType.Element)
                            matched.Add(XElement.Parse(it.Current.OuterXml));
                        else
                            matched.Add(new XElement("value", it.Current.Value));
                    }
                }
                var resultDoc = new XDocument(
                    new XDeclaration("1.0", "utf-8", "yes"),
                    new XElement("xpathResults",
                        new XAttribute("query", xpath),
                        new XAttribute("count", matched.Count),
                        matched));
                return (resultDoc.Declaration + Environment.NewLine + resultDoc.ToString(), matched.Count, null);
            }

            var scalarDoc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("xpathResults",
                    new XAttribute("query", xpath),
                    new XElement("scalar", eval?.ToString() ?? "")));
            return (scalarDoc.Declaration + Environment.NewLine + scalarDoc.ToString(), 1, null);
        }
        catch (Exception ex)
        {
            return (string.Empty, 0, $"Biểu thức XPath không hợp lệ: {ex.Message}");
        }
    }

    public List<Dictionary<string, string>> ParseXmlToPreviewRows(string xmlContent)
    {
        var rows = new List<Dictionary<string, string>>();
        var doc = XDocument.Parse(xmlContent);
        if (doc.Root == null) return rows;

        foreach (var node in doc.Root.Elements())
        {
            var row = new Dictionary<string, string>();
            foreach (var attr in node.Attributes())
                row["@" + attr.Name.LocalName] = attr.Value;
            foreach (var child in node.Elements())
                row[child.Name.LocalName] = child.Value;
            rows.Add(row);
        }
        return rows;
    }

    public async Task<(bool Success, string Message, List<string> Errors, List<Dictionary<string, string>> Preview)> ImportXmlAsync(
        string target, string xmlContent, int currentUserId)
    {
        string schema = target switch
        {
            "SanPham" => "SanPham.xsd",
            "DanhMuc" => "DanhMuc.xsd",
            "DonHangItems" => "OrderItems.xsd",
            _ => throw new ArgumentException("Loại dữ liệu import không hợp lệ.")
        };

        var (isValid, errors) = ValidateXmlWithXsd(xmlContent, schema);
        if (!isValid)
        {
            return (false, "File XML không đạt chuẩn XSD. Vui lòng kiểm tra lỗi bên dưới.", errors, new());
        }

        var preview = ParseXmlToPreviewRows(xmlContent);
        var doc = XDocument.Parse(xmlContent);

        if (target == "DanhMuc")
        {
            int inserted = 0, updated = 0;
            var existing = await _repo.GetCategoriesAsync();
            foreach (var el in doc.Root!.Elements("category"))
            {
                var ten = el.Element("TenDanhMuc")?.Value.Trim() ?? "";
                var moTa = el.Element("MoTa")?.Value.Trim();
                var found = existing.FirstOrDefault(c => c.TenDanhMuc.Equals(ten, StringComparison.OrdinalIgnoreCase));
                if (found == null)
                {
                    await _repo.CreateCategoryAsync(new DanhMuc { TenDanhMuc = ten, MoTa = moTa });
                    inserted++;
                }
                else
                {
                    found.MoTa = moTa;
                    await _repo.UpdateCategoryAsync(found);
                    updated++;
                }
            }
            return (true, $"Đã đọc XML & lưu SQL Server thành công: thêm {inserted} danh mục, cập nhật {updated} danh mục.", errors, preview);
        }

        if (target == "SanPham")
        {
            int inserted = 0, updated = 0;
            var existingProducts = await _repo.GetProductsAsync();
            var categories = await _repo.GetCategoriesAsync();

            foreach (var el in doc.Root!.Elements("furniture"))
            {
                var tenSp = el.Element("TenSanPham")?.Value.Trim() ?? "";
                int maDm = int.TryParse(el.Attribute("idDanhMuc")?.Value, out var dmAttr) ? dmAttr : 0;
                if (maDm == 0)
                {
                    var tenDm = el.Element("TenDanhMuc")?.Value.Trim();
                    maDm = categories.FirstOrDefault(c => c.TenDanhMuc.Equals(tenDm, StringComparison.OrdinalIgnoreCase))?.MaDanhMuc
                           ?? categories.First().MaDanhMuc;
                }

                var model = new SanPham
                {
                    MaDanhMuc = maDm,
                    TenSanPham = tenSp,
                    MoTa = el.Element("MoTa")?.Value.Trim(),
                    HinhAnhChinh = el.Element("HinhAnhChinh")?.Value.Trim(),
                    Model3D = el.Element("Model3D")?.Value.Trim(),
                    GiaBan = decimal.Parse(el.Element("GiaBan")?.Value ?? "0", CultureInfo.InvariantCulture),
                    SoLuongTon = int.Parse(el.Element("SoLuongTon")?.Value ?? "0", CultureInfo.InvariantCulture),
                    TrangThai = byte.Parse(el.Element("TrangThai")?.Value ?? "1", CultureInfo.InvariantCulture)
                };

                var found = existingProducts.FirstOrDefault(p => p.TenSanPham.Equals(tenSp, StringComparison.OrdinalIgnoreCase));
                if (found == null)
                {
                    await _repo.CreateProductAsync(model);
                    inserted++;
                }
                else
                {
                    model.MaSanPham = found.MaSanPham;
                    await _repo.UpdateProductAsync(model);
                    updated++;
                }
            }
            return (true, $"Đã xác thực XSD & lưu vào SQL Server: thêm mới {inserted} sản phẩm, cập nhật {updated} sản phẩm.", errors, preview);
        }

        if (target == "DonHangItems")
        {
            var customer = await _db.QuerySingleAsync(
                "SELECT TOP 1 u.MaNguoiDung, u.HoTen, u.SoDienThoai, ISNULL(u.DiaChi, N'Tại cửa hàng') FROM dbo.KhachHang kh JOIN dbo.NguoiDung u ON u.MaNguoiDung = kh.MaNguoiDung ORDER BY CASE WHEN u.MaNguoiDung = @Uid THEN 0 ELSE 1 END, u.MaNguoiDung",
                r => (Id: r.GetInt32(0), Ten: r.GetString(1), Sdt: r.GetString(2), DiaChi: r.GetString(3)),
                new SqlParameter("@Uid", currentUserId));

            if (customer.Id == 0)
                return (false, "Không tìm thấy hồ sơ Khách hàng trong SQL Server để tạo đơn hàng.", errors, preview);

            int orderId = await _repo.PlaceOrderXmlAsync(customer.Id, customer.Ten, customer.Sdt, customer.DiaChi, xmlContent, null);
            return (true, $"Đã đọc XML giỏ hàng, kiểm tra XSD và thực thi sp_DatHangXml thành công! Mã đơn hàng mới: #{orderId}.", errors, preview);
        }

        return (false, "Chưa hỗ trợ loại dữ liệu này.", errors, preview);
    }

    public static string BuildOrderItemsXml(IEnumerable<CartItemViewModel> items)
    {
        var doc = new XDocument(
            new XElement("items",
                items.Select(i =>
                    new XElement("item",
                        new XAttribute("MaSanPham", i.MaSanPham),
                        new XAttribute("SoLuong", i.SoLuong)))));
        return doc.ToString(SaveOptions.DisableFormatting);
    }
}
