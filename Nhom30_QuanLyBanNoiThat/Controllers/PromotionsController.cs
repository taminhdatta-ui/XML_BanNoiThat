using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize]
public class PromotionsController : Controller
{
    private readonly FurnitureRepository _repo;
    private readonly XmlTechService _xml;

    public PromotionsController(FurnitureRepository repo, XmlTechService xml)
    {
        _repo = repo;
        _xml = xml;
    }

    [Authorize(Roles = "QuanTri")]
    [HttpGet]
    public async Task<IActionResult> ExportXml()
    {
        var xml = await _xml.ExportTableXmlAsync("KhuyenMai");
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", "KhuyenMai.xml");
    }

    [Authorize(Roles = "QuanTri")]
    [HttpGet]
    public async Task<IActionResult> ExportHtml()
    {
        var xml = await _xml.ExportTableXmlAsync("KhuyenMai");
        var html = _xml.TransformXmlWithXslt(xml, "KhuyenMai.xsl");
        return Content(html, "text/html", Encoding.UTF8);
    }

    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Keyword = q;
        if (User.IsInRole(RoleNames.KhachHang))
        {
            int uid = AuthService.GetCurrentUserId(User);
            return View(await _repo.GetPromotionsAsync(q, uid, onlyValidForCustomer: true));
        }
        return View(await _repo.GetPromotionsAsync(q));
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q)
    {
        var list = User.IsInRole(RoleNames.KhachHang)
            ? await _repo.GetPromotionsAsync(q, AuthService.GetCurrentUserId(User), onlyValidForCustomer: true)
            : await _repo.GetPromotionsAsync(q);
        return Json(list.Select(k => new
        {
            k.MaKhuyenMai,
            k.MaCode,
            k.MoTa,
            k.LoaiGiam,
            k.GiaTriGiam,
            k.MaKhachHang,
            k.TenKhachHang,
            ngayKetThuc = k.NgayKetThuc.ToString("dd/MM/yyyy")
        }));
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
        return View(new KhuyenMai { NgayKetThuc = DateTime.Today.AddMonths(3), LoaiGiam = "PERCENT", GiaTriGiam = 10 });
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KhuyenMai model)
    {
        if (string.IsNullOrWhiteSpace(model.MaCode))
            ModelState.AddModelError(nameof(model.MaCode), "Vui lòng nhập mã code.");
        if (!ModelState.IsValid)
        {
            ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
            return View(model);
        }

        try
        {
            await _repo.CreatePromotionAsync(model);
            TempData["Success"] = "Tạo mã khuyến mãi thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
            return View(model);
        }
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _repo.GetPromotionAsync(id);
        if (item == null) return NotFound();
        ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
        return View(item);
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(KhuyenMai model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
            return View(model);
        }
        try
        {
            await _repo.UpdatePromotionAsync(model);
            TempData["Success"] = "Cập nhật khuyến mãi thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
            return View(model);
        }
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _repo.DeletePromotionAsync(id);
            TempData["Success"] = "Đã xóa khuyến mãi.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Không thể xóa mã đã được áp dụng cho đơn hàng: " + ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
