using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;
using Website_BánNộiThất_XML.Services;

namespace Website_BánNộiThất_XML.Controllers;

public class XmlController : Controller
{
    private readonly XmlDocumentService _xmlDoc;
    private readonly XDocumentService _xDoc;
    private readonly DataXmlServices _dataXml;
    private readonly DatabaseInitService _dbInit;
    private readonly XmlPathHelper _paths;
    private readonly FurnitureRepository _repo;

    public XmlController(
        XmlDocumentService xmlDoc,
        XDocumentService xDoc,
        DataXmlServices dataXml,
        DatabaseInitService dbInit,
        XmlPathHelper paths,
        FurnitureRepository repo)
    {
        _xmlDoc = xmlDoc;
        _xDoc = xDoc;
        _dataXml = dataXml;
        _dbInit = dbInit;
        _paths = paths;
        _repo = repo;
    }

    public IActionResult Index()
    {
        return View();
    }

    // ==================== BÀI 1: XmlDocument & XPath ====================
    public IActionResult Bai1(string? xpath, string? keyword)
    {
        var vm = _xmlDoc.LoadAndInspect(xpath, keyword);
        return View(vm);
    }

    // ==================== BÀI 2: CRUD XML bằng XmlDocument ====================
    public IActionResult Bai2(string? keyword, int? editId)
    {
        var vm = _xmlDoc.LoadAndInspect(null, keyword);
        ViewBag.DanhMucs = _xDoc.LoadCategoriesFromXml();
        ViewBag.EditProduct = editId.HasValue ? _xmlDoc.GetById(editId.Value) : new SanPham();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai2Save(SanPham sp)
    {
        if (sp.MaSanPham > 0 && _xmlDoc.GetById(sp.MaSanPham) != null)
        {
            _xmlDoc.UpdateProduct(sp);
            TempData["Success"] = $"Đã cập nhật sản phẩm #{sp.MaSanPham} trong SanPham.xml bằng XmlDocument.";
        }
        else
        {
            _xmlDoc.AddProduct(sp);
            TempData["Success"] = $"Đã thêm '{sp.TenSanPham}' vào SanPham.xml bằng XmlDocument.";
        }
        return RedirectToAction(nameof(Bai2));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai2Delete(int id)
    {
        _xmlDoc.DeleteProduct(id);
        TempData["Success"] = $"Đã xóa sản phẩm #{id} khỏi SanPham.xml.";
        return RedirectToAction(nameof(Bai2));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai2ReloadFromSql()
    {
        _xmlDoc.ReloadFromSql();
        TempData["Success"] = "Đã nạp lại SanPham.xml từ SQL Server.";
        return RedirectToAction(nameof(Bai2));
    }

    // ==================== BÀI 3: SQL Server -> XML (FOR XML & DataSet) ====================
    public IActionResult Bai3(string[]? tables)
    {
        var (spPath, dsPath, xsdPath, forXml, dsXml, count) = _dataXml.ExportSqlServerToXml(tables);
        ViewBag.SanPhamXmlPath = spPath;
        ViewBag.DataSetXmlPath = dsPath;
        ViewBag.XsdPath = xsdPath;
        ViewBag.ForXmlPreview = forXml;
        ViewBag.DataSetPreview = dsXml;
        ViewBag.TotalRows = count;
        ViewBag.SelectedTables = tables ?? TableDefs.OrderedForExport;
        return View();
    }

    // ==================== BÀI 4: XML -> SQL Server (DataSet.ReadXml) ====================
    [HttpGet]
    public IActionResult Bai4()
    {
        var dsPath = _paths.GetXmlPath("DataSet_NoiThat.xml");
        if (!System.IO.File.Exists(dsPath)) _dataXml.ExportSqlServerToXml();
        ViewBag.XmlPath = dsPath;
        ViewBag.XmlPreview = System.IO.File.ReadAllText(dsPath, Encoding.UTF8);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai4Run(IFormFile? xmlFile)
    {
        string? tempPath = null;
        if (xmlFile != null && xmlFile.Length > 0)
        {
            tempPath = _paths.GetXmlPath("Upload_DataSet_Bai4.xml");
            using var fs = System.IO.File.Create(tempPath);
            xmlFile.CopyTo(fs);
        }

        var (added, updated, skipped, details, errors) = _dataXml.ImportDataSetXmlToSqlServer(tempPath);
        ViewBag.XmlPath = tempPath ?? _paths.GetXmlPath("DataSet_NoiThat.xml");
        ViewBag.XmlPreview = System.IO.File.ReadAllText((string)ViewBag.XmlPath, Encoding.UTF8);
        ViewBag.Added = added;
        ViewBag.Updated = updated;
        ViewBag.Skipped = skipped;
        ViewBag.Details = details;
        ViewBag.Errors = errors;
        ViewBag.Executed = true;
        return View("Bai4");
    }

    // ==================== BÀI 5: XDocument CRUD, tìm kiếm, lọc, sắp xếp ====================
    public IActionResult Bai5(string? keyword, int? maDanhMuc, string? sortBy, int? editId)
    {
        var products = _xDoc.QueryProducts(keyword, maDanhMuc, sortBy);
        ViewBag.DanhMucs = _xDoc.LoadCategoriesFromXml();
        ViewBag.Keyword = keyword;
        ViewBag.MaDanhMuc = maDanhMuc;
        ViewBag.SortBy = sortBy;
        ViewBag.EditProduct = editId.HasValue
            ? products.FirstOrDefault(x => x.MaSanPham == editId.Value) ?? new SanPham()
            : new SanPham();
        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai5Save(SanPham sp)
    {
        if (sp.MaSanPham > 0 && _xDoc.UpdateWithXDocument(sp))
            TempData["Success"] = $"Đã cập nhật sản phẩm #{sp.MaSanPham} bằng XDocument.";
        else
        {
            _xDoc.AddWithXDocument(sp);
            TempData["Success"] = $"Đã thêm '{sp.TenSanPham}' vào XML bằng XDocument.";
        }
        return RedirectToAction(nameof(Bai5));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai5Delete(int id)
    {
        _xDoc.DeleteWithXDocument(id);
        TempData["Success"] = $"Đã xóa sản phẩm #{id} bằng XDocument.";
        return RedirectToAction(nameof(Bai5));
    }

    // ==================== BÀI 6: LINQ to XML nhiều tệp ====================
    public IActionResult Bai6(bool refresh = false)
    {
        var queries = _xDoc.RunBai6Queries(refresh);
        ViewBag.Refreshed = refresh;
        return View(queries);
    }

    // ==================== BÀI 7: XML sang HTML (Card sản phẩm + Mở trình duyệt) ====================
    public IActionResult Bai7(string type = "SanPham")
    {
        var (htmlPath, htmlContent) = _dataXml.TransformXmlToHtml(type);
        ViewBag.Type = type;
        ViewBag.HtmlPath = htmlPath;
        ViewBag.HtmlContent = htmlContent;
        ViewBag.FileName = Path.GetFileName(htmlPath);
        return View();
    }

    public IActionResult OpenLocalReport(string file)
    {
        var safeFile = Path.GetFileName(file);
        var path = _paths.GetReportPath(safeFile);
        if (!System.IO.File.Exists(path)) return NotFound();

        try
        {
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            TempData["Success"] = $"Đã gửi lệnh mở {safeFile} bằng trình duyệt mặc định.";
        }
        catch
        {
            // Fallback trả thẳng nội dung HTML để trình duyệt mở tab mới
        }
        return File(System.IO.File.ReadAllBytes(path), "text/html; charset=utf-8");
    }

    // ==================== BÀI 8: Live Search trên XML ====================
    public IActionResult Bai8()
    {
        return View();
    }

    [HttpGet]
    public IActionResult TimKiem(string q = "")
    {
        var (items, elapsedMs) = _dataXml.LiveSearchXml(q);
        return Json(new { total = items.Count, elapsedMs, items });
    }

    // ==================== BÀI 9: SQL Server / MySQL -> XML + Download ====================
    public IActionResult Bai9(string db = "SqlServer", string table = "SanPham")
    {
        var kind = db.Equals("MySql", StringComparison.OrdinalIgnoreCase) ? DbKind.MySql : DbKind.SqlServer;
        ViewBag.Db = kind.ToString();
        ViewBag.Table = table;
        try
        {
            var (path, xml, count) = _dataXml.ExportTableToXml(kind, table);
            ViewBag.FileName = Path.GetFileName(path);
            ViewBag.XmlContent = xml;
            ViewBag.RowCount = count;
        }
        catch (Exception ex)
        {
            ViewBag.Error = $"Không kết nối được {kind}: {ex.Message}";
        }
        return View();
    }

    public IActionResult DownloadXml(string file)
    {
        var safeFile = Path.GetFileName(file);
        var path = _paths.GetXmlPath(safeFile);
        if (!System.IO.File.Exists(path))
        {
            path = _paths.GetReportPath(safeFile);
            if (!System.IO.File.Exists(path)) return NotFound();
        }
        return File(System.IO.File.ReadAllBytes(path), "application/xml", safeFile);
    }

    // ==================== BÀI 10: XML -> CSDL có kiểm tra lỗi ====================
    [HttpGet]
    public IActionResult Bai10()
    {
        var (rows, errs, xml) = _dataXml.PreviewAndValidateProductXml();
        ViewBag.XmlContent = xml;
        ViewBag.Errors = errs;
        return View(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai10Preview(IFormFile? xmlFile, string? rawXml)
    {
        try
        {
            (List<SanPham> rows, List<string> errs, string xml) res;
            if (xmlFile != null && xmlFile.Length > 0)
            {
                using var s = xmlFile.OpenReadStream();
                res = _dataXml.PreviewAndValidateProductXml(s);
            }
            else if (!string.IsNullOrWhiteSpace(rawXml))
            {
                using var ms = new MemoryStream(Encoding.UTF8.GetBytes(rawXml));
                res = _dataXml.PreviewAndValidateProductXml(ms);
            }
            else
            {
                res = _dataXml.PreviewAndValidateProductXml();
            }

            ViewBag.XmlContent = res.xml;
            ViewBag.Errors = res.errs;
            return View("Bai10", res.rows);
        }
        catch (Exception ex)
        {
            ViewBag.XmlContent = rawXml ?? "";
            ViewBag.Errors = new List<string> { $"XML không hợp lệ: {ex.Message}" };
            return View("Bai10", new List<SanPham>());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai10Import(string xmlContent)
    {
        try
        {
            var (added, updated, skipped, errs) = _dataXml.ImportValidatedProductsToSql(xmlContent);
            if (errs.Count > 0)
            {
                ViewBag.Errors = errs;
                ViewBag.XmlContent = xmlContent;
                using var ms = new MemoryStream(Encoding.UTF8.GetBytes(xmlContent));
                var (rows, _, _) = _dataXml.PreviewAndValidateProductXml(ms);
                return View("Bai10", rows);
            }
            TempData["Success"] = $"Nhập XML vào SQL Server thành công: Thêm {added}, Cập nhật {updated}, Giữ nguyên {skipped}.";
            return RedirectToAction(nameof(Bai10));
        }
        catch (Exception ex)
        {
            ViewBag.Errors = new List<string> { $"Lỗi xử lý XML: {ex.Message}" };
            ViewBag.XmlContent = xmlContent;
            return View("Bai10", new List<SanPham>());
        }
    }

    // ==================== BÀI 11: Đồng bộ 2 chiều bằng XML ====================
    public IActionResult Bai11(string table = "SanPham", string direction = "SqlToMySql")
    {
        ViewBag.Direction = direction;
        var vm = _dataXml.RunDatabaseSync(table, direction, execute: false);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai11Execute(string table = "SanPham", string direction = "SqlToMySql")
    {
        ViewBag.Direction = direction;
        var vm = _dataXml.RunDatabaseSync(table, direction, execute: true);
        return View("Bai11", vm);
    }

    // ==================== BÀI 12: Khởi tạo CSDL & Báo cáo XML + XSLT ====================
    public IActionResult Bai12(DateTime? tuNgay, DateTime? denNgay)
    {
        var from = tuNgay ?? DateTime.Today.AddDays(-30);
        var to = denNgay ?? DateTime.Today;
        ViewBag.TuNgay = from.ToString("yyyy-MM-dd");
        ViewBag.DenNgay = to.ToString("yyyy-MM-dd");

        try
        {
            var (xmlPath, xsltPath, htmlPath, xmlContent, htmlContent) = _dataXml.GenerateSalesReport(from, to);
            ViewBag.XmlPath = xmlPath;
            ViewBag.XsltPath = xsltPath;
            ViewBag.HtmlPath = htmlPath;
            ViewBag.XmlContent = xmlContent;
            ViewBag.HtmlContent = htmlContent;
        }
        catch (Exception ex)
        {
            ViewBag.ReportError = ex.Message;
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Bai12InitDb(string kind)
    {
        var dbKind = kind.Equals("MySql", StringComparison.OrdinalIgnoreCase) ? DbKind.MySql : DbKind.SqlServer;
        var (ok, msg) = _dbInit.InitializeDatabase(dbKind);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Bai12));
    }
}
