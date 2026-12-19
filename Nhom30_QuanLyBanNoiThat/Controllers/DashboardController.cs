using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly AuthService _auth;
    private readonly FurnitureRepository _repo;

    public DashboardController(AuthService auth, FurnitureRepository repo)
    {
        _auth = auth;
        _repo = repo;
    }

    public async Task<IActionResult> Index()
    {
        int userId = AuthService.GetCurrentUserId(User);
        var user = await _auth.GetUserByIdAsync(userId);
        if (user == null) return RedirectToAction("Login", "Account");

        var vm = await _repo.BuildDashboardAsync(user);
        return View(vm);
    }
}
