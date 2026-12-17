using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;
using Microsoft.Data.SqlClient;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Services;

/// <summary>
/// Khởi tạo CSDL SQL Server / MySQL từ thư mục App_Data/Scripts.
/// </summary>
public class DatabaseInitService
{
    private readonly Db _db;
    private readonly XmlPathHelper _paths;

    public DatabaseInitService(Db db, XmlPathHelper paths)
    {
        _db = db;
        _paths = paths;
    }

    public (bool ok, string message) InitializeDatabase(DbKind kind)
    {
        try
        {
            var scriptName = kind == DbKind.SqlServer ? "SqlServer.sql" : "MySql.sql";
            var path = _paths.GetScriptPath(scriptName);
            if (!File.Exists(path))
                return (false, $"Không tìm thấy kịch bản: {path}");

            var sql = File.ReadAllText(path, Encoding.UTF8);
            int batches = _db.RunScript(sql, kind);
            return (true, $"Khởi tạo {kind} thành công! Đã thực thi {batches} lô lệnh từ {scriptName}.");
        }
        catch (Exception ex)
        {
            return (false, $"Lỗi khởi tạo {kind}: {ex.Message}");
        }
    }
}

/// <summary>
/// Tổng hợp các dịch vụ XML từ Bài 3, 4, 7, 8, 9, 10, 11, 12.
/// </summary>
public class DataXmlServices
{
    private readonly Db _db;
    private readonly DbFactories _factories;
    private readonly TableService _tableService;
    private readonly XmlPathHelper _paths;

    public DataXmlServices(Db db, DbFactories factories, TableService tableService, XmlPathHelper paths)
    {
        _db = db;
        _factories = factories;
        _tableService = tableService;
        _paths = paths;
    }

    // ==================== BÀI 3: SQL SERVER SANG XML (FOR XML & DataSet.WriteXml) ====================

    public (string sanPhamXmlPath, string dataSetXmlPath, string xsdPath, string forXmlPreview, string dataSetPreview, int rowCount)
        ExportSqlServerToXml(string[]? selectedTables = null)
    {
        var tables = (selectedTables != null && selectedTables.Length > 0)
            ? selectedTables.Where(t => TableDefs.All.ContainsKey(t)).ToArray()
            : TableDefs.OrderedForExport;

        // 1. Dùng FOR XML PATH để xuất SanPham.xml chuẩn từ SQL Server
        string forXmlContent;
        using (var conn = (SqlConnection)_db.OpenConnection(DbKind.SqlServer))
        {
            const string forXmlSql = @"
                SELECT MaSanPham AS '@MaSanPham',
                       TenSanPham, MaDanhMuc, ISNULL(MoTa,'') AS MoTa,
                       GiaBan, SoLuongTon, ISNULL(HinhAnh,'') AS HinhAnh,
                       ISNULL(Model3D,'') AS Model3D, ISNULL(ChatLieu,'') AS ChatLieu,
                       ISNULL(KichThuoc,'') AS KichThuoc, ISNULL(MauSac,'') AS MauSac,
                       TrangThai
                FROM SanPham
                ORDER BY MaSanPham
                FOR XML PATH('SanPham'), ROOT('SanPhams'), ELEMENTS";
            using var cmd = new SqlCommand(forXmlSql, conn);
            using var xr = cmd.ExecuteXmlReader();
            var xdoc = XDocument.Load(xr);
            var spPath = _paths.GetXmlPath("SanPham.xml");
            xdoc.Save(spPath);
            forXmlContent = File.ReadAllText(spPath, Encoding.UTF8);
        }

        // 2. Dùng SqlDataAdapter + DataSet.WriteXml() + WriteXmlSchema()
        var ds = new DataSet("NguyenPhatFurnitureDataSet");
        int totalRows = 0;
        using (var conn = (SqlConnection)_db.OpenConnection(DbKind.SqlServer))
        {
            foreach (var table in tables)
            {
                var def = TableDefs.Get(table);
                using var adapter = new SqlDataAdapter($"SELECT {string.Join(", ", def.Columns)} FROM {def.Name} ORDER BY {def.PrimaryKey}", conn);
                var dt = new DataTable(def.Name);
                adapter.Fill(dt);
                totalRows += dt.Rows.Count;
                ds.Tables.Add(dt);
            }
        }

        var dsPath = _paths.GetXmlPath("DataSet_NoiThat.xml");
        var xsdPath = _paths.GetXmlPath("DataSet_NoiThat.xsd");
        ds.WriteXml(dsPath, XmlWriteMode.WriteSchema);
        ds.WriteXmlSchema(xsdPath);

        var dsPreview = File.ReadAllText(dsPath, Encoding.UTF8);
        return (_paths.GetXmlPath("SanPham.xml"), dsPath, xsdPath, forXmlContent, dsPreview, totalRows);
    }

    // ==================== BÀI 4: XML SANG SQL SERVER (DataSet.ReadXml -> Upsert) ====================

    public (int added, int updated, int skipped, List<string> details, List<string> errors)
        ImportDataSetXmlToSqlServer(string? customXmlPath = null)
    {
        var path = customXmlPath ?? _paths.GetXmlPath("DataSet_NoiThat.xml");
        if (!File.Exists(path))
        {
            ExportSqlServerToXml();
        }

        var ds = new DataSet();
        ds.ReadXml(path);

        int totalAdded = 0, totalUpdated = 0, totalSkipped = 0;
        var details = new List<string>();
        var errors = new List<string>();

        foreach (var tableName in TableDefs.OrderedForExport)
        {
            if (!ds.Tables.Contains(tableName)) continue;
            var dt = ds.Tables[tableName]!;
            var def = TableDefs.Get(tableName);
            var (a, u, s, errs) = _tableService.Upsert(DbKind.SqlServer, def, dt);
            totalAdded += a;
            totalUpdated += u;
            totalSkipped += s;
            details.Add($"Bảng {tableName}: Thêm mới {a}, Cập nhật {u}, Giữ nguyên {s} (Tổng {dt.Rows.Count} dòng).");
            errors.AddRange(errs.Select(e => $"[{tableName}] {e}"));
        }

        return (totalAdded, totalUpdated, totalSkipped, details, errors);
    }

    // ==================== BÀI 7: XML SANG HTML (Card sản phẩm + Danh sách KH) ====================

    public (string htmlPath, string htmlContent) TransformXmlToHtml(string type = "SanPham")
    {
        bool isCustomer = type.Equals("KhachHang", StringComparison.OrdinalIgnoreCase);
        var tableName = isCustomer ? "KhachHang" : "SanPham";
        var xsltName = isCustomer ? "DanhSachKhachHang.xslt" : "DanhSachSanPham.xslt";
        var reportName = isCustomer ? "KhachHang.html" : "SanPham.html";

        var xmlPath = _paths.EnsureTableXmlFromSql(tableName, forceRefresh: true);
        var xsltPath = _paths.GetXsltPath(xsltName);
        var outPath = _paths.GetReportPath(reportName);

        var transform = new XslCompiledTransform();
        transform.Load(xsltPath);
        transform.Transform(xmlPath, outPath);

        return (outPath, File.ReadAllText(outPath, Encoding.UTF8));
    }

    // ==================== BÀI 8: LIVE SEARCH TRÊN XML ====================

    public (List<object> items, long elapsedMs) LiveSearchXml(string keyword)
    {
        var sw = Stopwatch.StartNew();
        var spPath = _paths.EnsureTableXmlFromSql("SanPham");
        var dmPath = _paths.EnsureTableXmlFromSql("DanhMuc");

        var spDoc = XDocument.Load(spPath);
        var dmDoc = XDocument.Load(dmPath);

        var cats = dmDoc.Descendants("DanhMuc")
            .ToDictionary(
                x => (string?)x.Attribute("MaDanhMuc") ?? "",
                x => (string?)x.Element("TenDanhMuc") ?? "");

        var norm = XmlPathHelper.RemoveDiacritics(keyword ?? "");
        var results = spDoc.Descendants("SanPham")
            .Select(x => new
            {
                ma = (int?)x.Attribute("MaSanPham") ?? 0,
                ten = (string?)x.Element("TenSanPham") ?? "",
                maDm = (string?)x.Element("MaDanhMuc") ?? "",
                gia = decimal.TryParse((string?)x.Element("GiaBan"), NumberStyles.Any, CultureInfo.InvariantCulture, out var g) ? g : 0m,
                hinhAnh = (string?)x.Element("HinhAnh") ?? "/images/products/sofa-emerald.svg",
                chatLieu = (string?)x.Element("ChatLieu") ?? "",
                mauSac = (string?)x.Element("MauSac") ?? "",
                co3D = !string.IsNullOrWhiteSpace((string?)x.Element("Model3D"))
            })
            .Where(x =>
            {
                if (string.IsNullOrWhiteSpace(norm)) return true;
                var dmName = cats.GetValueOrDefault(x.maDm, "");
                var hay = XmlPathHelper.RemoveDiacritics($"{x.ten} {dmName} {x.chatLieu} {x.mauSac}");
                return hay.Contains(norm);
            })
            .Take(12)
            .Select(x => (object)new
            {
                x.ma,
                x.ten,
                danhMuc = cats.GetValueOrDefault(x.maDm, ""),
                gia = x.gia,
                giaFormatted = x.gia.ToString("N0") + " đ",
                x.hinhAnh,
                x.chatLieu,
                x.mauSac,
                x.co3D,
                url = $"/SanPham/ChiTiet/{x.ma}"
            })
            .ToList();

        sw.Stop();
        return (results, sw.ElapsedMilliseconds);
    }

    // ==================== BÀI 9: SQL SERVER / MYSQL SANG XML ====================

    public (string xmlPath, string xmlContent, int rowCount) ExportTableToXml(DbKind kind, string tableName)
    {
        var def = TableDefs.Get(tableName);
        var dt = _tableService.LoadTable(def.Name, kind);
        var doc = _tableService.ToXml(dt, def);
        var fileName = $"{def.Name}_{kind}.xml";
        var path = _paths.GetXmlPath(fileName);
        doc.Save(path);
        return (path, File.ReadAllText(path, Encoding.UTF8), dt.Rows.Count);
    }

    // ==================== BÀI 10: XML SANG CSDL CÓ KIỂM TRA HỢP LỆ ====================

    public (List<SanPham> previewRows, List<string> validationErrors, string xmlContent)
        PreviewAndValidateProductXml(Stream? uploadedStream = null)
    {
        XDocument doc;
        if (uploadedStream != null)
        {
            doc = XDocument.Load(uploadedStream);
        }
        else
        {
            var mauPath = _paths.GetMauPath("SanPhamMau.xml");
            doc = XDocument.Load(mauPath);
        }

        var validCatIds = _db.Query("SELECT MaDanhMuc FROM DanhMuc")
            .AsEnumerable()
            .Select(r => Convert.ToInt32(r["MaDanhMuc"]))
            .ToHashSet();

        var list = new List<SanPham>();
        var errors = new List<string>();
        int idx = 0;

        foreach (var el in doc.Descendants("SanPham"))
        {
            idx++;
            int.TryParse((string?)el.Attribute("MaSanPham") ?? (string?)el.Element("MaSanPham"), out int id);
            var ten = ((string?)el.Element("TenSanPham") ?? "").Trim();
            bool okCat = int.TryParse((string?)el.Element("MaDanhMuc"), out int catId);
            bool okPrice = decimal.TryParse((string?)el.Element("GiaBan"), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price);
            bool okQty = int.TryParse((string?)el.Element("SoLuongTon"), out int qty);

            if (string.IsNullOrWhiteSpace(ten))
                errors.Add($"Dòng {idx}: Thiếu Tên sản phẩm (TenSanPham).");
            if (!okCat || !validCatIds.Contains(catId))
                errors.Add($"Dòng {idx} ({ten}): MaDanhMuc '{(string?)el.Element("MaDanhMuc")}' không tồn tại trong SQL Server.");
            if (!okPrice || price < 0)
                errors.Add($"Dòng {idx} ({ten}): GiaBan '{(string?)el.Element("GiaBan")}' phải là số >= 0.");
            if (!okQty || qty < 0)
                errors.Add($"Dòng {idx} ({ten}): SoLuongTon '{(string?)el.Element("SoLuongTon")}' phải là số nguyên >= 0.");

            list.Add(new SanPham
            {
                MaSanPham = id,
                TenSanPham = ten,
                MaDanhMuc = catId,
                MoTa = (string?)el.Element("MoTa"),
                GiaBan = price,
                SoLuongTon = qty,
                HinhAnh = (string?)el.Element("HinhAnh"),
                Model3D = (string?)el.Element("Model3D"),
                ChatLieu = (string?)el.Element("ChatLieu"),
                KichThuoc = (string?)el.Element("KichThuoc"),
                MauSac = (string?)el.Element("MauSac"),
                TrangThai = (string?)el.Element("TrangThai") ?? "Đang bán"
            });
        }

        if (list.Count == 0)
            errors.Add("Tệp XML không chứa phần tử <SanPham> nào.");

        return (list, errors, doc.ToString());
    }

    public (int added, int updated, int skipped, List<string> errors) ImportValidatedProductsToSql(string xmlContent)
    {
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(xmlContent));
        var (_, validationErrors, _) = PreviewAndValidateProductXml(ms);
        if (validationErrors.Count > 0)
            return (0, 0, 0, validationErrors);

        var doc = XDocument.Parse(xmlContent);
        var def = TableDefs.Get("SanPham");
        var dt = _tableService.XmlToDataTable(doc, def);
        return _tableService.Upsert(DbKind.SqlServer, def, dt);
    }

    // ==================== BÀI 11: ĐỒNG BỘ 2 CHIỀU SQL SERVER <-> XML <-> MYSQL ====================

    public SyncResultViewModel RunDatabaseSync(string tableName = "SanPham", string direction = "SqlToMySql", bool execute = false)
    {
        bool reverse = direction.Equals("MySqlToSql", StringComparison.OrdinalIgnoreCase);
        var sourceKind = reverse ? DbKind.MySql : DbKind.SqlServer;
        var targetKind = reverse ? DbKind.SqlServer : DbKind.MySql;

        var sw = Stopwatch.StartNew();
        var vm = new SyncResultViewModel
        {
            SourceDb = sourceKind.ToString(),
            TargetDb = targetKind.ToString(),
            TableName = tableName
        };

        try
        {
            var def = TableDefs.Get(tableName);
            vm.Logs.Add($"[1/4] Đọc bảng '{def.Name}' từ CSDL nguồn ({vm.SourceDb})...");
            var sourceDt = _tableService.LoadTable(def.Name, sourceKind);
            vm.Logs.Add($"      → Đã đọc {sourceDt.Rows.Count} bản ghi từ {vm.SourceDb}.");

            vm.Logs.Add("[2/4] Xuất dữ liệu ra tệp XML trung gian bằng LINQ to XML...");
            var xmlDoc = _tableService.ToXml(sourceDt, def);
            var midPath = _paths.GetXmlPath($"Sync_{def.Name}_{vm.SourceDb}_To_{vm.TargetDb}.xml");
            xmlDoc.Save(midPath);
            vm.IntermediateXmlPath = midPath;
            vm.IntermediateXmlPreview = File.ReadAllText(midPath, Encoding.UTF8);
            vm.Logs.Add($"      → Đã lưu tệp XML trung gian: {midPath}");

            vm.Logs.Add($"[3/4] Đọc tệp XML trung gian & đối chiếu với CSDL đích ({vm.TargetDb})...");
            var readDoc = XDocument.Load(midPath);
            var xmlDt = _tableService.XmlToDataTable(readDoc, def);
            var targetDt = _tableService.LoadTable(def.Name, targetKind);
            vm.Diffs = _tableService.Compare(xmlDt, targetDt, def);

            vm.AddedCount = vm.Diffs.Count(d => d.Action == "ThemMoi");
            vm.UpdatedCount = vm.Diffs.Count(d => d.Action == "CapNhat");
            vm.SkippedCount = vm.Diffs.Count(d => d.Action == "BoQua");
            vm.Logs.Add($"      → Kết quả đối chiếu: +{vm.AddedCount} thêm mới, ~{vm.UpdatedCount} cập nhật, ={vm.SkippedCount} bỏ qua.");

            if (execute)
            {
                vm.Logs.Add($"[4/4] Ghi dữ liệu từ XML vào {vm.TargetDb} trong giao dịch...");
                var (added, updated, skipped, errs) = _tableService.Upsert(targetKind, def, xmlDt);
                vm.AddedCount = added;
                vm.UpdatedCount = updated;
                vm.SkippedCount = skipped;
                vm.Executed = true;
                vm.Logs.Add($"      → Đồng bộ hoàn tất: Thêm mới {added}, Cập nhật {updated}, Bỏ qua {skipped}.");
                foreach (var e in errs) vm.Logs.Add($"      ! Lỗi: {e}");
            }
            else
            {
                vm.Logs.Add($"[4/4] Chế độ xem trước (Preview) — chưa ghi vào {vm.TargetDb}.");
            }
        }
        catch (Exception ex)
        {
            vm.Error = ex.Message;
            vm.Logs.Add($"[LỖI] {ex.Message}");
        }
        finally
        {
            sw.Stop();
            vm.ElapsedMs = sw.ElapsedMilliseconds;
        }

        return vm;
    }

    // ==================== BÀI 12: BÁO CÁO XML VÀ XSLT ====================

    public (string xmlPath, string xsltPath, string htmlPath, string xmlContent, string htmlContent)
        GenerateSalesReport(DateTime? tuNgay = null, DateTime? denNgay = null)
    {
        var from = tuNgay ?? DateTime.Today.AddDays(-30);
        var to = (denNgay ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);

        const string sql = @"
            SELECT sp.MaSanPham, sp.TenSanPham, dm.TenDanhMuc,
                   AVG(ct.DonGia) AS DonGiaTB,
                   SUM(ct.SoLuong) AS SoLuongDaBan,
                   SUM(ct.ThanhTien) AS DoanhThu
            FROM ChiTietDonHang ct
            INNER JOIN DonHang dh ON dh.MaDonHang = ct.MaDonHang
            INNER JOIN SanPham sp ON sp.MaSanPham = ct.MaSanPham
            INNER JOIN DanhMuc dm ON dm.MaDanhMuc = sp.MaDanhMuc
            WHERE dh.TrangThai <> N'Đã hủy'
              AND dh.NgayDat >= @from AND dh.NgayDat <= @to
            GROUP BY sp.MaSanPham, sp.TenSanPham, dm.TenDanhMuc
            ORDER BY DoanhThu DESC";

        var dt = _db.Query(sql, new() { ["@from"] = from, ["@to"] = to });

        var orderCount = Convert.ToInt32(_db.Scalar(
            "SELECT COUNT(1) FROM DonHang WHERE TrangThai <> N'Đã hủy' AND NgayDat >= @from AND NgayDat <= @to",
            new() { ["@from"] = from, ["@to"] = to }));

        decimal totalRevenue = dt.AsEnumerable().Sum(r => Convert.ToDecimal(r["DoanhThu"]));
        int totalQty = dt.AsEnumerable().Sum(r => Convert.ToInt32(r["SoLuongDaBan"]));

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement("BaoCaoBanHang",
                new XElement("DoanhNghiep",
                    new XElement("Ten", "NGUYÊN PHÁT FURNITURE"),
                    new XElement("DiaChi", "48 Cao Thắng, Thanh Bình, Hải Châu, Đà Nẵng"),
                    new XElement("DienThoai", "0905 688 999"),
                    new XElement("Website", "https://nguyenphatfurniture.vn")
                ),
                new XElement("NgayXuatBaoCao", DateTime.Now.ToString("dd/MM/yyyy HH:mm")),
                new XElement("KyBaoCao", $"{from:dd/MM/yyyy} – {to:dd/MM/yyyy}"),
                new XElement("TongHop",
                    new XElement("TongDonHang", orderCount),
                    new XElement("TongSoLuongBan", totalQty),
                    new XElement("TongDoanhThu", totalRevenue.ToString("0", CultureInfo.InvariantCulture))
                ),
                new XElement("DanhSachSanPham",
                    dt.AsEnumerable().Select(r =>
                    {
                        var rev = Convert.ToDecimal(r["DoanhThu"]);
                        var pct = totalRevenue > 0 ? Math.Round((rev / totalRevenue) * 100m, 1) : 0m;
                        return new XElement("SanPham",
                            new XAttribute("MaSanPham", Convert.ToInt32(r["MaSanPham"])),
                            new XElement("TenSanPham", r["TenSanPham"]?.ToString() ?? ""),
                            new XElement("TenDanhMuc", r["TenDanhMuc"]?.ToString() ?? ""),
                            new XElement("DonGia", Convert.ToDecimal(r["DonGiaTB"]).ToString("0", CultureInfo.InvariantCulture)),
                            new XElement("SoLuongDaBan", Convert.ToInt32(r["SoLuongDaBan"])),
                            new XElement("TyTrongPhanTram", pct.ToString("0.0", CultureInfo.InvariantCulture)),
                            new XElement("DoanhThu", rev.ToString("0", CultureInfo.InvariantCulture))
                        );
                    })
                )
            )
        );

        var xmlPath = _paths.GetReportPath("BaoCaoBanHang.xml");
        var xsltPath = _paths.GetXsltPath("BaoCaoTemplate.xslt");
        var htmlPath = _paths.GetReportPath("BaoCaoBanHang.html");

        doc.Save(xmlPath);

        var xslt = new XslCompiledTransform();
        xslt.Load(xsltPath);
        xslt.Transform(xmlPath, htmlPath);

        return (xmlPath, xsltPath, htmlPath, File.ReadAllText(xmlPath, Encoding.UTF8), File.ReadAllText(htmlPath, Encoding.UTF8));
    }
}
