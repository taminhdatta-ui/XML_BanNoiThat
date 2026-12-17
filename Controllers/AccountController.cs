using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly FurnitureRepository _repo;

    public AccountController(FurnitureRepository repo)
    {
        _repo = repo;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("Admin") || User.IsInRole("NhanVien"))
                return RedirectToAction("Index", "Admin");
            return RedirectToAction("Index", "Home");
        }
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        var acc = _repo.Authenticate(model.TenDangNhap, model.MatKhau);
        if (acc == null)
        {
            ModelState.AddModelError("", "Sai tên đăng nhập, mật khẩu hoặc tài khoản đã bị khóa.");
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        await SignInAccountAsync(acc);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        if (acc.VaiTro is "Admin" or "NhanVien")
            return RedirectToAction("Index", "Admin");

        TempData["Success"] = $"Chào mừng {acc.HoTen ?? acc.TenDangNhap} quay trở lại!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var (ok, err) = _repo.RegisterCustomer(model);
        if (!ok)
        {
            ModelState.AddModelError("", err);
            return View(model);
        }

        var acc = _repo.Authenticate(model.TenDangNhap, model.MatKhau);
        if (acc != null)
            await SignInAccountAsync(acc);

        TempData["Success"] = "Đăng ký tài khoản thành công!";
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Bạn đã đăng xuất.";
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        TempData["Error"] = "Bạn không có quyền truy cập khu vực quản trị.";
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInAccountAsync(TaiKhoan acc)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, acc.TenDangNhap),
            new(ClaimTypes.Role, acc.VaiTro)
        };
        if (!string.IsNullOrWhiteSpace(acc.HoTen))
            claims.Add(new("FullName", acc.HoTen));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }
}
