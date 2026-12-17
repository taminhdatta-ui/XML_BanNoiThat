using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Controllers;

public class HomeController : Controller
{
    private readonly Db _db;
    private readonly FurnitureRepository _repo;

    public HomeController(Db db, FurnitureRepository repo)
    {
        _db = db;
        _repo = repo;
    }

    public IActionResult Index()
    {
        var (ok, err) = _db.TryPing(DbKind.SqlServer);
        if (!ok)
        {
            return View(new HomeViewModel { DbReady = false, DbError = err });
        }

        try
        {
            var allProducts = _repo.GetProducts();
            var categories = _repo.GetCategories();
            var orderCount = Convert.ToInt32(_db.Scalar("SELECT COUNT(1) FROM DonHang"));

            var vm = new HomeViewModel
            {
                DbReady = true,
                DanhMucs = categories,
                SanPhamNoiBat = allProducts.Where(p => p.TrangThai == "Nổi bật").Take(4).ToList(),
                SanPhamMoi = allProducts.Where(p => p.TrangThai == "Mới").Take(4).ToList(),
                TongSanPham = allProducts.Count,
                TongMoHinh3D = allProducts.Count(p => !string.IsNullOrWhiteSpace(p.Model3D)),
                TongDonHang = orderCount
            };

            if (vm.SanPhamNoiBat.Count == 0)
                vm.SanPhamNoiBat = allProducts.Take(4).ToList();
            if (vm.SanPhamMoi.Count == 0)
                vm.SanPhamMoi = allProducts.Skip(4).Take(4).ToList();

            return View(vm);
        }
        catch (Exception ex)
        {
            return View(new HomeViewModel { DbReady = false, DbError = ex.Message });
        }
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
