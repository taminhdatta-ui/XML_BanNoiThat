using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize(Roles = "QuanTri")]
public class UsersController : Controller
{
    private readonly FurnitureRepository _repo;
    private readonly AuthService _auth;
    private readonly XmlTechService _xml;

    public UsersController(FurnitureRepository repo, AuthService auth, XmlTechService xml)
    {
        _repo = repo;
        _auth = auth;
        _xml = xml;
    }

    [HttpGet]
    public async Task<IActionResult> ExportXml(string target = "NhanVien")
    {
        var table = target == "KhachHang" ? "KhachHang" : "NhanVien";
        var xml = await _xml.ExportTableXmlAsync(table);
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", $"{table}.xml");
    }

    [HttpGet]
    public async Task<IActionResult> ExportHtml(string target = "NhanVien")
    {
        var table = target == "KhachHang" ? "KhachHang" : "NhanVien";
        var xml = await _xml.ExportTableXmlAsync(table);
        var html = _xml.TransformXmlWithXslt(xml, $"{table}.xsl");
        return Content(html, "text/html", Encoding.UTF8);
    }

    public async Task<IActionResult> Index(string? q, string? role)
    {
        ViewBag.Roles = await _repo.GetRolesAsync();
        ViewBag.Keyword = q;
        ViewBag.SelectedRole = role;
        return View(await _repo.GetUsersAsync(q, role));
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q, string? role)
    {
        var list = await _repo.GetUsersAsync(q, role);
        return Json(list.Select(u => new
        {
            u.MaNguoiDung,
            u.HoTen,
            u.Email,
            u.SoDienThoai,
            u.DiaChi,
            u.TenVaiTro,
            roleDisplay = RoleNames.ToDisplayName(u.TenVaiTro),
            u.MaNhanVien,
            u.ChucVu,
            u.TrangThai
        }));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Roles = await _repo.GetRolesAsync();
        return View(new UserFormViewModel { TrangThai = 1 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Roles = await _repo.GetRolesAsync();
            return View(model);
        }

        try
        {
            await _repo.CreateUserAsync(model);
            TempData["Success"] = "Tạo tài khoản người dùng thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            ViewBag.Roles = await _repo.GetRolesAsync();
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _auth.GetUserByIdAsync(id);
        if (user == null) return NotFound();

        ViewBag.Roles = await _repo.GetRolesAsync();
        return View(new UserFormViewModel
        {
            MaNguoiDung = user.MaNguoiDung,
            MaVaiTro = user.MaVaiTro,
            Email = user.Email,
            HoTen = user.HoTen,
            SoDienThoai = user.SoDienThoai,
            DiaChi = user.DiaChi,
            TrangThai = user.TrangThai,
            MaNhanVien = user.MaNhanVien,
            ChucVu = user.ChucVu,
            GioiTinh = user.GioiTinh
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Roles = await _repo.GetRolesAsync();
            return View(model);
        }

        try
        {
            await _repo.UpdateUserAsync(model);
            TempData["Success"] = "Cập nhật người dùng thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi: " + ex.Message);
            ViewBag.Roles = await _repo.GetRolesAsync();
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        await _repo.ToggleUserStatusAsync(id);
        TempData["Success"] = $"Đã thay đổi trạng thái tài khoản #{id}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendNotification(int userId, string tieuDe, string? noiDung)
    {
        if (string.IsNullOrWhiteSpace(tieuDe))
        {
            TempData["Error"] = "Tiêu đề thông báo không được trống.";
            return RedirectToAction(nameof(Index));
        }
        await _repo.SendNotificationAsync(userId, tieuDe, noiDung);
        TempData["Success"] = $"Đã gửi thông báo đến người dùng #{userId}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (id == AuthService.GetCurrentUserId(User))
        {
            TempData["Error"] = "Không thể xóa chính tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }
        try
        {
            await _repo.DeleteUserAsync(id);
            TempData["Success"] = "Đã xóa tài khoản.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Không thể xóa tài khoản đã có dữ liệu liên kết (gợi ý: dùng nút Khóa tài khoản). Chi tiết: " + ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}
