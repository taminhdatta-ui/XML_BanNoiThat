using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

public class AccountController : Controller
{
    private readonly AuthService _auth;
    private readonly SqlHelper _db;

    public AccountController(AuthService auth, SqlHelper db)
    {
        _auth = auth;
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Dashboard");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _auth.AuthenticateAsync(model.Email, model.MatKhau);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
            return View(model);
        }

        if (user.TrangThai == 0)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản này đang bị khóa.");
            return View(model);
        }

        var principal = AuthService.BuildPrincipal(user);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && model.ReturnUrl != "/" && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            int newId = await _auth.RegisterCustomerAsync(model);
            var user = await _auth.GetUserByIdAsync(newId);
            if (user != null)
            {
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    AuthService.BuildPrincipal(user));
                TempData["Success"] = "Đăng ký tài khoản khách hàng thành công!";
                return RedirectToAction("Index", "Dashboard");
            }
            return RedirectToAction(nameof(Login));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Không thể đăng ký: " + ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _auth.GetUserByIdAsync(AuthService.GetCurrentUserId(User));
        if (user == null) return RedirectToAction(nameof(Login));
        return View(user);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(string hoTen, string soDienThoai, string? diaChi, string? matKhauMoi)
    {
        int id = AuthService.GetCurrentUserId(User);
        try
        {
            if (!string.IsNullOrWhiteSpace(matKhauMoi))
            {
                await _db.ExecuteAsync(
                    "UPDATE dbo.NguoiDung SET HoTen=@Ten, SoDienThoai=@Sdt, DiaChi=@Dc, MatKhau=@Mk WHERE MaNguoiDung=@Id",
                    new Microsoft.Data.SqlClient.SqlParameter("@Ten", hoTen.Trim()),
                    new Microsoft.Data.SqlClient.SqlParameter("@Sdt", soDienThoai.Trim()),
                    new Microsoft.Data.SqlClient.SqlParameter("@Dc", (object?)diaChi?.Trim() ?? DBNull.Value),
                    new Microsoft.Data.SqlClient.SqlParameter("@Mk", matKhauMoi),
                    new Microsoft.Data.SqlClient.SqlParameter("@Id", id));
            }
            else
            {
                await _db.ExecuteAsync(
                    "UPDATE dbo.NguoiDung SET HoTen=@Ten, SoDienThoai=@Sdt, DiaChi=@Dc WHERE MaNguoiDung=@Id",
                    new Microsoft.Data.SqlClient.SqlParameter("@Ten", hoTen.Trim()),
                    new Microsoft.Data.SqlClient.SqlParameter("@Sdt", soDienThoai.Trim()),
                    new Microsoft.Data.SqlClient.SqlParameter("@Dc", (object?)diaChi?.Trim() ?? DBNull.Value),
                    new Microsoft.Data.SqlClient.SqlParameter("@Id", id));
            }
            TempData["Success"] = "Cập nhật hồ sơ cá nhân thành công.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Lỗi cập nhật: " + ex.Message;
        }
        return RedirectToAction(nameof(Profile));
    }

    public IActionResult AccessDenied() => View();
}
