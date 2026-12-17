using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;
using Website_BánNộiThất_XML.Services;

namespace Website_BánNộiThất_XML.Controllers;

[Authorize(Roles = "Admin,NhanVien")]
public class AdminController : Controller
{
    private readonly FurnitureRepository _repo;
    private readonly DataXmlServices _dataXml;
    private readonly DatabaseInitService _dbInit;
    private readonly IWebHostEnvironment _env;

    public AdminController(FurnitureRepository repo, DataXmlServices dataXml, DatabaseInitService dbInit, IWebHostEnvironment env)
    {
        _repo = repo;
        _dataXml = dataXml;
        _dbInit = dbInit;
        _env = env;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(Index));
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);

        var acc = _repo.Authenticate(model.TenDangNhap, model.MatKhau);
        if (acc == null)
        {
            ModelState.AddModelError("", "Sai tên đăng nhập hoặc mật khẩu.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, acc.TenDangNhap),
            new(ClaimTypes.Role, acc.VaiTro)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Index()
    {
        return View(_repo.GetDashboardStats());
    }

    public IActionResult BaoCao(DateTime? tuNgay, DateTime? denNgay)
    {
        var from = tuNgay ?? DateTime.Today.AddDays(-30);
        var to = denNgay ?? DateTime.Today;
        return View(_repo.GetRevenueReport(from, to));
    }

    // ==================== DANH MỤC ====================

    public IActionResult DanhMuc(int? editId)
    {
        ViewBag.EditItem = editId.HasValue ? _repo.GetCategoryById(editId.Value) : new DanhMuc();
        return View(_repo.GetCategories());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LuuDanhMuc(DanhMuc model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.EditItem = model;
            return View("DanhMuc", _repo.GetCategories());
        }
        _repo.SaveCategory(model);
        TempData["Success"] = "Đã lưu danh mục thành công.";
        return RedirectToAction(nameof(DanhMuc));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult XoaDanhMuc(int id)
    {
        var (ok, err) = _repo.DeleteCategory(id);
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa danh mục." : err;
        return RedirectToAction(nameof(DanhMuc));
    }

    // ==================== SẢN PHẨM ====================

    public IActionResult SanPham(string? search, int? maDanhMuc)
    {
        var filter = new ProductFilterModel { TuKhoa = search, MaDanhMuc = maDanhMuc };
        ViewBag.DanhMucs = _repo.GetCategories();
        ViewBag.Search = search;
        ViewBag.MaDanhMuc = maDanhMuc;
        return View(_repo.GetProducts(filter, includeInactive: true));
    }

    [HttpGet]
    public IActionResult SuaSanPham(int? id)
    {
        ViewBag.DanhMucs = _repo.GetCategories();
        ViewBag.ExistingModels = GetAvailableModels();
        if (!id.HasValue || id == 0)
            return View(new SanPham());

        var sp = _repo.GetProductById(id.Value);
        if (sp == null) return NotFound();
        return View(sp);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaSanPham(SanPham model, IFormFile? imageFile, IFormFile? model3dFile)
    {
        if (imageFile != null && imageFile.Length > 0)
        {
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            var allowed = new[] { ".png", ".jpg", ".jpeg", ".webp", ".svg" };
            if (!allowed.Contains(ext))
                ModelState.AddModelError("HinhAnh", "Chỉ hỗ trợ ảnh .png, .jpg, .jpeg, .webp, .svg");
            else
            {
                var safeName = $"{Guid.NewGuid():N}{ext}";
                var saveDir = Path.Combine(_env.WebRootPath, "images", "products");
                Directory.CreateDirectory(saveDir);
                await using var fs = System.IO.File.Create(Path.Combine(saveDir, safeName));
                await imageFile.CopyToAsync(fs);
                model.HinhAnh = $"/images/products/{safeName}";
            }
        }

        if (model3dFile != null && model3dFile.Length > 0)
        {
            var ext = Path.GetExtension(model3dFile.FileName).ToLowerInvariant();
            if (ext is not (".glb" or ".gltf"))
                ModelState.AddModelError("Model3D", "Chỉ hỗ trợ mô hình 3D định dạng .glb hoặc .gltf");
            else
            {
                var safeName = $"{Path.GetFileNameWithoutExtension(model3dFile.FileName)}-{Guid.NewGuid().ToString("N")[..6]}{ext}";
                var saveDir = Path.Combine(_env.WebRootPath, "models");
                Directory.CreateDirectory(saveDir);
                await using var fs = System.IO.File.Create(Path.Combine(saveDir, safeName));
                await model3dFile.CopyToAsync(fs);
                model.Model3D = $"/models/{safeName}";
            }
        }

        if (!ModelState.IsValid)
        {
            ViewBag.DanhMucs = _repo.GetCategories();
            ViewBag.ExistingModels = GetAvailableModels();
            return View(model);
        }

        _repo.SaveProduct(model);
        TempData["Success"] = $"Đã lưu sản phẩm '{model.TenSanPham}'.";
        return RedirectToAction(nameof(SanPham));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult XoaSanPham(int id)
    {
        var (ok, err) = _repo.DeleteProduct(id);
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa sản phẩm." : err;
        return RedirectToAction(nameof(SanPham));
    }

    // ==================== NHÂN VIÊN & ĐƠN HÀNG ====================

    public IActionResult NhanVien(string? search, int? editId)
    {
        ViewBag.Search = search;
        if (editId.HasValue)
        {
            var nv = _repo.GetStaffById(editId.Value);
            ViewBag.EditItem = nv != null
                ? new NhanVienFormModel
                {
                    MaTaiKhoan = nv.MaTaiKhoan,
                    TenDangNhap = nv.TenDangNhap,
                    HoTen = nv.HoTen ?? "",
                    SoDienThoai = nv.SoDienThoai,
                    Email = nv.Email,
                    VaiTro = nv.VaiTro,
                    TrangThai = nv.TrangThai
                }
                : new NhanVienFormModel();
        }
        else
        {
            ViewBag.EditItem = new NhanVienFormModel();
        }
        return View(_repo.GetStaffList(search));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LuuNhanVien(NhanVienFormModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.EditItem = model;
            return View("NhanVien", _repo.GetStaffList());
        }
        var (ok, err) = _repo.SaveStaff(model);
        if (!ok)
        {
            TempData["Error"] = err;
            ViewBag.EditItem = model;
            return View("NhanVien", _repo.GetStaffList());
        }
        TempData["Success"] = "Đã lưu thông tin nhân viên thành công.";
        return RedirectToAction(nameof(NhanVien));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult XoaNhanVien(int id)
    {
        var (ok, err) = _repo.DeleteStaff(id, User.Identity?.Name);
        TempData[ok ? "Success" : "Error"] = ok ? "Đã xóa nhân viên." : err;
        return RedirectToAction(nameof(NhanVien));
    }

    public IActionResult DonHang(string? status)
    {
        ViewBag.Status = status;
        return View(_repo.GetOrders(status: status));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CapNhatTrangThaiDon(int maDonHang, string trangThai)
    {
        _repo.UpdateOrderStatus(maDonHang, trangThai);
        TempData["Success"] = $"Đã cập nhật trạng thái đơn #{maDonHang} thành '{trangThai}'.";
        return RedirectToAction(nameof(DonHang));
    }

    // ==================== ỨNG DỤNG 12 & XUẤT BÁO CÁO XML / HTML TỪ ADMIN ====================

    public IActionResult UngDung12(DateTime? tuNgay, DateTime? denNgay)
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
    public IActionResult UngDung12InitDb(string kind)
    {
        var dbKind = kind.Equals("MySql", StringComparison.OrdinalIgnoreCase) ? DbKind.MySql : DbKind.SqlServer;
        var (ok, msg) = _dbInit.InitializeDatabase(dbKind);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(UngDung12));
    }

    public IActionResult XuatBaoCaoXml()
    {
        var (xmlPath, _, _, _, _) = _dataXml.GenerateSalesReport();
        var bytes = System.IO.File.ReadAllBytes(xmlPath);
        return File(bytes, "application/xml", "BaoCaoBanHang.xml");
    }

    public IActionResult XuatBaoCaoHtml()
    {
        var (_, _, htmlPath, _, _) = _dataXml.GenerateSalesReport();
        var bytes = System.IO.File.ReadAllBytes(htmlPath);
        return File(bytes, "text/html; charset=utf-8");
    }

    private List<string> GetAvailableModels()
    {
        var dir = Path.Combine(_env.WebRootPath, "models");
        if (!Directory.Exists(dir)) return new List<string>();
        return Directory.GetFiles(dir)
            .Where(f => f.EndsWith(".glb", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".gltf", StringComparison.OrdinalIgnoreCase))
            .Select(f => "/models/" + Path.GetFileName(f))
            .OrderBy(x => x)
            .ToList();
    }
}
