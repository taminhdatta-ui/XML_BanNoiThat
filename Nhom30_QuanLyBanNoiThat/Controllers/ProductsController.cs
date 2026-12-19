using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
public class ProductsController : Controller
{
    private readonly FurnitureRepository _repo;
    private readonly XmlTechService _xml;

    public ProductsController(FurnitureRepository repo, XmlTechService xml)
    {
        _repo = repo;
        _xml = xml;
    }

    public async Task<IActionResult> Index(string? q, int? categoryId)
    {
        ViewBag.Categories = await _repo.GetCategoriesAsync();
        ViewBag.Keyword = q;
        ViewBag.CategoryId = categoryId;
        return View(await _repo.GetProductsAsync(q, categoryId));
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q, int? categoryId)
    {
        var items = await _repo.GetProductsAsync(q, categoryId);
        return Json(items.Select(p => new
        {
            p.MaSanPham,
            p.TenSanPham,
            p.TenDanhMuc,
            p.HinhAnhChinh,
            p.GiaBan,
            giaBanFormatted = p.GiaBan.ToString("N0") + " đ",
            p.SoLuongTon,
            p.TrangThai
        }));
    }

    [HttpGet]
    public async Task<IActionResult> ExportXml()
    {
        var xml = await _xml.ExportTableXmlAsync("SanPham");
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", "SanPham.xml");
    }

    [HttpGet]
    public async Task<IActionResult> ExportHtml(bool download = false)
    {
        var xml = await _xml.ExportTableXmlAsync("SanPham");
        var html = _xml.TransformXmlWithXslt(xml, "SanPham.xsl");
        if (download)
            return File(Encoding.UTF8.GetBytes(html), "text/html", "BaoCaoSanPham_XSLT.html");
        return Content(html, "text/html", Encoding.UTF8);
    }

    [Authorize(Roles = "QuanTri")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportXml(IFormFile? xmlFile)
    {
        if (xmlFile == null || xmlFile.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn file .xml sản phẩm để nhập.";
            return RedirectToAction(nameof(Index));
        }

        using var reader = new StreamReader(xmlFile.OpenReadStream(), Encoding.UTF8);
        var content = await reader.ReadToEndAsync();
        var (ok, msg, errs, _) = await _xml.ImportXmlAsync("SanPham", content, AuthService.GetCurrentUserId(User));
        TempData[ok ? "Success" : "Error"] = ok ? msg : $"{msg} {string.Join("; ", errs)}";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "QuanTri")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Categories = await _repo.GetCategoriesAsync();
        return View(new SanPham { TrangThai = 1, SoLuongTon = 10 });
    }

    [Authorize(Roles = "QuanTri")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SanPham model)
    {
        if (string.IsNullOrWhiteSpace(model.TenSanPham))
            ModelState.AddModelError(nameof(model.TenSanPham), "Vui lòng nhập tên sản phẩm.");
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _repo.GetCategoriesAsync();
            return View(model);
        }

        try
        {
            await _repo.CreateProductAsync(model);
            TempData["Success"] = "Thêm sản phẩm nội thất thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            ViewBag.Categories = await _repo.GetCategoriesAsync();
            return View(model);
        }
    }

    [Authorize(Roles = "QuanTri")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _repo.GetProductAsync(id);
        if (item == null) return NotFound();
        ViewBag.Categories = await _repo.GetCategoriesAsync();
        return View(item);
    }

    [Authorize(Roles = "QuanTri")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SanPham model)
    {
        if (string.IsNullOrWhiteSpace(model.TenSanPham))
            ModelState.AddModelError(nameof(model.TenSanPham), "Vui lòng nhập tên sản phẩm.");
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _repo.GetCategoriesAsync();
            return View(model);
        }

        try
        {
            await _repo.UpdateProductAsync(model);
            TempData["Success"] = "Cập nhật sản phẩm thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            ViewBag.Categories = await _repo.GetCategoriesAsync();
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStock(int id, int soLuongTon, string? returnTo = null)
    {
        try
        {
            await _repo.UpdateProductStockAsync(id, soLuongTon);
            TempData["Success"] = $"Đã cập nhật tồn kho sản phẩm #{id} thành {Math.Max(0, soLuongTon)}.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Lỗi cập nhật tồn kho: " + ex.Message;
        }
        if (returnTo == "Dashboard") return RedirectToAction("Index", "Dashboard");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "QuanTri")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _repo.DeleteProductAsync(id);
            TempData["Success"] = "Đã xóa sản phẩm.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Không thể xóa sản phẩm đã phát sinh đơn hàng/đánh giá (gợi ý: chuyển trạng thái sang Ẩn hoặc Ngừng bán). Chi tiết: " + ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
