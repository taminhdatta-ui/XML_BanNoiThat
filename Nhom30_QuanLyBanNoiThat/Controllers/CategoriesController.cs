using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize(Roles = "QuanTri")]
public class CategoriesController : Controller
{
    private readonly FurnitureRepository _repo;
    private readonly XmlTechService _xml;

    public CategoriesController(FurnitureRepository repo, XmlTechService xml)
    {
        _repo = repo;
        _xml = xml;
    }

    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Keyword = q;
        return View(await _repo.GetCategoriesAsync(q));
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q)
    {
        var list = await _repo.GetCategoriesAsync(q);
        return Json(list);
    }

    [HttpGet]
    public async Task<IActionResult> ExportXml()
    {
        var xml = await _xml.ExportTableXmlAsync("DanhMuc");
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", "DanhMuc.xml");
    }

    [HttpGet]
    public async Task<IActionResult> ExportHtml(bool download = false)
    {
        var xml = await _xml.ExportTableXmlAsync("DanhMuc");
        var html = _xml.TransformXmlWithXslt(xml, "DanhMuc.xsl");
        if (download)
            return File(Encoding.UTF8.GetBytes(html), "text/html", "BaoCaoDanhMuc_XSLT.html");
        return Content(html, "text/html", Encoding.UTF8);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportXml(IFormFile? xmlFile)
    {
        if (xmlFile == null || xmlFile.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn file .xml danh mục để nhập.";
            return RedirectToAction(nameof(Index));
        }

        using var reader = new StreamReader(xmlFile.OpenReadStream(), Encoding.UTF8);
        var content = await reader.ReadToEndAsync();
        var (ok, msg, errs, _) = await _xml.ImportXmlAsync("DanhMuc", content, AuthService.GetCurrentUserId(User));
        TempData[ok ? "Success" : "Error"] = ok ? msg : $"{msg} {string.Join("; ", errs)}";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Create() => View(new DanhMuc());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DanhMuc model)
    {
        if (string.IsNullOrWhiteSpace(model.TenDanhMuc))
            ModelState.AddModelError(nameof(model.TenDanhMuc), "Vui lòng nhập tên danh mục.");
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _repo.CreateCategoryAsync(model);
            TempData["Success"] = "Thêm danh mục thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _repo.GetCategoryAsync(id);
        if (item == null) return NotFound();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DanhMuc model)
    {
        if (string.IsNullOrWhiteSpace(model.TenDanhMuc))
            ModelState.AddModelError(nameof(model.TenDanhMuc), "Vui lòng nhập tên danh mục.");
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _repo.UpdateCategoryAsync(model);
            TempData["Success"] = "Cập nhật danh mục thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _repo.DeleteCategoryAsync(id);
            TempData["Success"] = "Đã xóa danh mục.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Không thể xóa danh mục (có thể đang có sản phẩm thuộc danh mục này): " + ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
