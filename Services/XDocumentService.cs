using System.Globalization;
using System.Xml.Linq;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Services;

/// <summary>
/// Bài 5 & Bài 6: XDocument, XElement và LINQ to XML trên nhiều tệp XML.
/// </summary>
public class XDocumentService
{
    private readonly XmlPathHelper _paths;

    public XDocumentService(XmlPathHelper paths)
    {
        _paths = paths;
    }

    // ==================== BÀI 5: XDocument CRUD, TÌM KIẾM, LỌC, SẮP XẾP ====================

    public List<SanPham> QueryProducts(string? keyword, int? maDanhMuc, string? sortBy)
    {
        var spPath = _paths.EnsureTableXmlFromSql("SanPham");
        var dmPath = _paths.EnsureTableXmlFromSql("DanhMuc");

        var spDoc = XDocument.Load(spPath);
        var dmDoc = XDocument.Load(dmPath);

        var categories = dmDoc.Descendants("DanhMuc")
            .ToDictionary(
                x => (int?)x.Attribute("MaDanhMuc") ?? 0,
                x => (string?)x.Element("TenDanhMuc") ?? "");

        var query = spDoc.Descendants("SanPham").Select(x => new SanPham
        {
            MaSanPham = (int?)x.Attribute("MaSanPham") ?? 0,
            TenSanPham = (string?)x.Element("TenSanPham") ?? "",
            MaDanhMuc = (int?)x.Element("MaDanhMuc") ?? 0,
            TenDanhMuc = categories.GetValueOrDefault((int?)x.Element("MaDanhMuc") ?? 0, ""),
            MoTa = (string?)x.Element("MoTa"),
            GiaBan = ParseDecimal((string?)x.Element("GiaBan")),
            SoLuongTon = (int?)x.Element("SoLuongTon") ?? 0,
            HinhAnh = (string?)x.Element("HinhAnh"),
            Model3D = (string?)x.Element("Model3D"),
            ChatLieu = (string?)x.Element("ChatLieu"),
            KichThuoc = (string?)x.Element("KichThuoc"),
            MauSac = (string?)x.Element("MauSac"),
            TrangThai = (string?)x.Element("TrangThai") ?? "Đang bán"
        });

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var norm = XmlPathHelper.RemoveDiacritics(keyword);
            query = query.Where(p =>
                XmlPathHelper.RemoveDiacritics($"{p.TenSanPham} {p.ChatLieu} {p.MauSac}").Contains(norm));
        }

        if (maDanhMuc.HasValue && maDanhMuc > 0)
        {
            query = query.Where(p => p.MaDanhMuc == maDanhMuc.Value);
        }

        query = sortBy switch
        {
            "gia-tang" => query.OrderBy(p => p.GiaBan),
            "gia-giam" => query.OrderByDescending(p => p.GiaBan),
            "ten" => query.OrderBy(p => p.TenSanPham),
            _ => query.OrderBy(p => p.MaSanPham)
        };

        return query.ToList();
    }

    public List<DanhMuc> LoadCategoriesFromXml()
    {
        var dmPath = _paths.EnsureTableXmlFromSql("DanhMuc");
        var doc = XDocument.Load(dmPath);
        return doc.Descendants("DanhMuc").Select(x => new DanhMuc
        {
            MaDanhMuc = (int?)x.Attribute("MaDanhMuc") ?? 0,
            TenDanhMuc = (string?)x.Element("TenDanhMuc") ?? "",
            MoTa = (string?)x.Element("MoTa")
        }).ToList();
    }

    public void AddWithXDocument(SanPham sp)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = XDocument.Load(path);
        var root = doc.Root ?? new XElement("SanPhams");

        int nextId = root.Elements("SanPham")
            .Select(x => (int?)x.Attribute("MaSanPham") ?? 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        var newElem = new XElement("SanPham",
            new XAttribute("MaSanPham", sp.MaSanPham > 0 ? sp.MaSanPham : nextId),
            new XElement("TenSanPham", sp.TenSanPham),
            new XElement("MaDanhMuc", sp.MaDanhMuc),
            new XElement("MoTa", sp.MoTa ?? ""),
            new XElement("GiaBan", sp.GiaBan.ToString("0", CultureInfo.InvariantCulture)),
            new XElement("SoLuongTon", sp.SoLuongTon),
            new XElement("HinhAnh", string.IsNullOrWhiteSpace(sp.HinhAnh) ? "/images/products/sofa-emerald.svg" : sp.HinhAnh),
            new XElement("Model3D", sp.Model3D ?? ""),
            new XElement("ChatLieu", sp.ChatLieu ?? ""),
            new XElement("KichThuoc", sp.KichThuoc ?? ""),
            new XElement("MauSac", sp.MauSac ?? ""),
            new XElement("TrangThai", string.IsNullOrWhiteSpace(sp.TrangThai) ? "Đang bán" : sp.TrangThai)
        );

        root.Add(newElem);
        doc.Save(path);
    }

    public bool UpdateWithXDocument(SanPham sp)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = XDocument.Load(path);
        var target = doc.Descendants("SanPham")
            .FirstOrDefault(x => (int?)x.Attribute("MaSanPham") == sp.MaSanPham);
        if (target == null) return false;

        target.SetElementValue("TenSanPham", sp.TenSanPham);
        target.SetElementValue("MaDanhMuc", sp.MaDanhMuc);
        target.SetElementValue("MoTa", sp.MoTa ?? "");
        target.SetElementValue("GiaBan", sp.GiaBan.ToString("0", CultureInfo.InvariantCulture));
        target.SetElementValue("SoLuongTon", sp.SoLuongTon);
        target.SetElementValue("HinhAnh", string.IsNullOrWhiteSpace(sp.HinhAnh) ? "/images/products/sofa-emerald.svg" : sp.HinhAnh);
        target.SetElementValue("Model3D", sp.Model3D ?? "");
        target.SetElementValue("ChatLieu", sp.ChatLieu ?? "");
        target.SetElementValue("KichThuoc", sp.KichThuoc ?? "");
        target.SetElementValue("MauSac", sp.MauSac ?? "");
        target.SetElementValue("TrangThai", string.IsNullOrWhiteSpace(sp.TrangThai) ? "Đang bán" : sp.TrangThai);

        doc.Save(path);
        return true;
    }

    public bool DeleteWithXDocument(int maSanPham)
    {
        var path = _paths.EnsureTableXmlFromSql("SanPham");
        var doc = XDocument.Load(path);
        var target = doc.Descendants("SanPham")
            .FirstOrDefault(x => (int?)x.Attribute("MaSanPham") == maSanPham);
        if (target == null) return false;

        target.Remove();
        doc.Save(path);
        return true;
    }

    // ==================== BÀI 6: LINQ TO XML TRÊN 4 TỆP XML ====================

    public List<LinqQueryResult> RunBai6Queries(bool refreshXmlFromSql = false)
    {
        var spDoc = XDocument.Load(_paths.EnsureTableXmlFromSql("SanPham", refreshXmlFromSql));
        var dmDoc = XDocument.Load(_paths.EnsureTableXmlFromSql("DanhMuc", refreshXmlFromSql));
        var dhDoc = XDocument.Load(_paths.EnsureTableXmlFromSql("DonHang", refreshXmlFromSql));
        var ctDoc = XDocument.Load(_paths.EnsureTableXmlFromSql("ChiTietDonHang", refreshXmlFromSql));

        var results = new List<LinqQueryResult>();

        // 1. Where + OrderByDescending: Sản phẩm có giá >= 10 triệu
        var q1 = (from sp in spDoc.Descendants("SanPham")
                  let gia = ParseDecimal((string?)sp.Element("GiaBan"))
                  where gia >= 10_000_000m
                  orderby gia descending
                  select new
                  {
                      Ma = (string?)sp.Attribute("MaSanPham") ?? "",
                      Ten = (string?)sp.Element("TenSanPham") ?? "",
                      ChatLieu = (string?)sp.Element("ChatLieu") ?? "",
                      Gia = gia
                  }).ToList();

        results.Add(new LinqQueryResult
        {
            Title = "Truy vấn 1: Lọc & sắp xếp sản phẩm cao cấp (Where + OrderByDescending)",
            CodeSnippet = "from sp in spDoc.Descendants(\"SanPham\")\nwhere (decimal)sp.Element(\"GiaBan\") >= 10000000\norderby (decimal)sp.Element(\"GiaBan\") descending\nselect new { Ma, Ten, ChatLieu, Gia }",
            Columns = new() { "Mã SP", "Tên sản phẩm", "Chất liệu", "Giá bán" },
            Rows = q1.Select(x => new List<string> { "#" + x.Ma, x.Ten, x.ChatLieu, x.Gia.ToString("N0") + " đ" }).ToList()
        });

        // 2. Join nhiều file XML: SanPham.xml + DanhMuc.xml
        var q2 = (from sp in spDoc.Descendants("SanPham")
                  join dm in dmDoc.Descendants("DanhMuc")
                      on (string?)sp.Element("MaDanhMuc") equals (string?)dm.Attribute("MaDanhMuc")
                  orderby (string?)dm.Element("TenDanhMuc"), (string?)sp.Element("TenSanPham")
                  select new
                  {
                      Ma = (string?)sp.Attribute("MaSanPham") ?? "",
                      Ten = (string?)sp.Element("TenSanPham") ?? "",
                      DanhMuc = (string?)dm.Element("TenDanhMuc") ?? "",
                      Mau = (string?)sp.Element("MauSac") ?? "",
                      Ton = (string?)sp.Element("SoLuongTon") ?? "0"
                  }).ToList();

        results.Add(new LinqQueryResult
        {
            Title = "Truy vấn 2: Kết hợp SanPham.xml và DanhMuc.xml (Join 2 tệp XML)",
            CodeSnippet = "from sp in spDoc.Descendants(\"SanPham\")\njoin dm in dmDoc.Descendants(\"DanhMuc\")\n  on (string)sp.Element(\"MaDanhMuc\") equals (string)dm.Attribute(\"MaDanhMuc\")",
            Columns = new() { "Mã SP", "Tên sản phẩm", "Danh mục", "Màu sắc", "Tồn kho" },
            Rows = q2.Select(x => new List<string> { "#" + x.Ma, x.Ten, x.DanhMuc, x.Mau, x.Ton }).ToList()
        });

        // 3. Join DonHang.xml + ChiTietDonHang.xml + GroupBy: Tính tổng giá trị từng đơn hàng
        var q3 = (from dh in dhDoc.Descendants("DonHang")
                  join ct in ctDoc.Descendants("ChiTietDonHang")
                      on (string?)dh.Attribute("MaDonHang") equals (string?)ct.Element("MaDonHang") into g
                  select new
                  {
                      MaDH = (string?)dh.Attribute("MaDonHang") ?? "",
                      NgayDat = (string?)dh.Element("NgayDat") ?? "",
                      TrangThai = (string?)dh.Element("TrangThai") ?? "",
                      SoMatHang = g.Count(),
                      TongSoLuong = g.Sum(x => (int?)x.Element("SoLuong") ?? 0),
                      TongGiaTri = g.Sum(x => ParseDecimal((string?)x.Element("ThanhTien")))
                  }).ToList();

        results.Add(new LinqQueryResult
        {
            Title = "Truy vấn 3: Tính tổng giá trị đơn hàng từ DonHang.xml + ChiTietDonHang.xml (GroupJoin + Sum)",
            CodeSnippet = "from dh in dhDoc.Descendants(\"DonHang\")\njoin ct in ctDoc.Descendants(\"ChiTietDonHang\")\n  on (string)dh.Attribute(\"MaDonHang\") equals (string)ct.Element(\"MaDonHang\") into g\nselect new { MaDH, SoMatHang = g.Count(), TongGiaTri = g.Sum(...) }",
            Columns = new() { "Mã ĐH", "Ngày đặt", "Trạng thái", "Số dòng CT", "Tổng SL", "Tổng giá trị (tính từ XML)" },
            Rows = q3.Select(x => new List<string> { "#" + x.MaDH, x.NgayDat, x.TrangThai, x.SoMatHang.ToString(), x.TongSoLuong.ToString(), x.TongGiaTri.ToString("N0") + " đ" }).ToList()
        });

        // 4. Thống kê số lượng & doanh thu theo từng sản phẩm đã bán (GroupBy + Sum)
        var q4 = (from ct in ctDoc.Descendants("ChiTietDonHang")
                  join sp in spDoc.Descendants("SanPham")
                      on (string?)ct.Element("MaSanPham") equals (string?)sp.Attribute("MaSanPham")
                  group new { ct, sp } by new
                  {
                      Ma = (string?)sp.Attribute("MaSanPham") ?? "",
                      Ten = (string?)sp.Element("TenSanPham") ?? ""
                  } into grp
                  let slBan = grp.Sum(x => (int?)x.ct.Element("SoLuong") ?? 0)
                  let doanhThu = grp.Sum(x => ParseDecimal((string?)x.ct.Element("ThanhTien")))
                  orderby doanhThu descending
                  select new { grp.Key.Ma, grp.Key.Ten, slBan, doanhThu }).ToList();

        results.Add(new LinqQueryResult
        {
            Title = "Truy vấn 4: Thống kê số lượng đã bán & doanh thu theo sản phẩm (Join + GroupBy + Sum)",
            CodeSnippet = "from ct in ctDoc.Descendants(\"ChiTietDonHang\")\njoin sp in spDoc.Descendants(\"SanPham\") ...\ngroup ... by sp into grp\nselect new { Ten, SLBan = grp.Sum(...), DoanhThu = grp.Sum(...) }",
            Columns = new() { "Mã SP", "Tên sản phẩm", "Số lượng đã bán", "Doanh thu" },
            Rows = q4.Select(x => new List<string> { "#" + x.Ma, x.Ten, x.slBan.ToString(), x.doanhThu.ToString("N0") + " đ" }).ToList()
        });

        // 5. Tổng hợp theo danh mục: Count, Sum, Average, Min, Max
        var q5 = (from dm in dmDoc.Descendants("DanhMuc")
                  join sp in spDoc.Descendants("SanPham")
                      on (string?)dm.Attribute("MaDanhMuc") equals (string?)sp.Element("MaDanhMuc") into spGroup
                  let prices = spGroup.Select(x => ParseDecimal((string?)x.Element("GiaBan"))).ToList()
                  select new
                  {
                      TenDM = (string?)dm.Element("TenDanhMuc") ?? "",
                      SoSP = spGroup.Count(),
                      TongTon = spGroup.Sum(x => (int?)x.Element("SoLuongTon") ?? 0),
                      GiaTB = prices.Count > 0 ? prices.Average() : 0m,
                      GiaMin = prices.Count > 0 ? prices.Min() : 0m,
                      GiaMax = prices.Count > 0 ? prices.Max() : 0m
                  }).ToList();

        results.Add(new LinqQueryResult
        {
            Title = "Truy vấn 5: Thống kê theo DanhMuc.xml (Count, Sum, Average, Min, Max)",
            CodeSnippet = "spGroup.Count(), spGroup.Sum(...), prices.Average(), prices.Min(), prices.Max()",
            Columns = new() { "Danh mục", "Số SP", "Tổng tồn", "Giá TB", "Thấp nhất", "Cao nhất" },
            Rows = q5.Select(x => new List<string> { x.TenDM, x.SoSP.ToString(), x.TongTon.ToString(), x.GiaTB.ToString("N0") + " đ", x.GiaMin.ToString("N0") + " đ", x.GiaMax.ToString("N0") + " đ" }).ToList()
        });

        // 6. Distinct: Danh sách chất liệu và màu sắc duy nhất trong SanPham.xml
        var materials = spDoc.Descendants("SanPham")
            .Select(x => ((string?)x.Element("ChatLieu") ?? "").Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .Distinct()
            .OrderBy(s => s)
            .ToList();

        results.Add(new LinqQueryResult
        {
            Title = "Truy vấn 6: Liệt kê các chất liệu nội thất duy nhất (Distinct)",
            CodeSnippet = "spDoc.Descendants(\"SanPham\").Select(x => (string)x.Element(\"ChatLieu\")).Distinct()",
            Columns = new() { "STT", "Chất liệu nội thất (Distinct)" },
            Rows = materials.Select((m, i) => new List<string> { (i + 1).ToString(), m }).ToList()
        });

        return results;
    }

    private static decimal ParseDecimal(string? raw)
        => decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m;
}
