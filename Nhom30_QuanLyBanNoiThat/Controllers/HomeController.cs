using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly FurnitureRepository _repo;

    public HomeController(FurnitureRepository repo)
    {
        _repo = repo;
    }

    public async Task<IActionResult> Index(int? categoryId, string? q, decimal? minPrice, decimal? maxPrice, string? sort, bool only3D = false)
    {
        var list = await _repo.GetProductsAsync(q, categoryId, onlyActive: true, minPrice, maxPrice, sort);
        if (only3D) list = list.Where(p => !string.IsNullOrWhiteSpace(p.Model3D)).ToList();

        var vm = new HomeViewModel
        {
            DanhMucs = await _repo.GetCategoriesAsync(),
            SanPhams = list,
            KhuyenMais = (await _repo.GetPromotionsAsync()).Where(k => k.MaKhachHang == null && k.NgayKetThuc >= DateTime.Now).ToList(),
            SelectedDanhMuc = categoryId,
            SearchKeyword = q,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Sort = sort,
            CartCount = HttpContext.Session.GetCart().Sum(i => i.SoLuong)
        };
        ViewBag.Only3D = only3D;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> SearchProducts(string? q, int? categoryId, decimal? minPrice, decimal? maxPrice, string? sort, bool only3D = false)
    {
        var items = await _repo.GetProductsAsync(q, categoryId, onlyActive: true, minPrice, maxPrice, sort);
        if (only3D) items = items.Where(p => !string.IsNullOrWhiteSpace(p.Model3D)).ToList();
        return Json(items.Select(p => new
        {
            p.MaSanPham,
            p.TenSanPham,
            p.TenDanhMuc,
            p.MoTa,
            p.HinhAnhChinh,
            p.Model3D,
            p.GiaBan,
            GiaBanFormatted = p.GiaBan.ToString("N0") + " đ",
            p.SoLuongTon,
            p.SaoTrungBinh,
            p.SoDanhGia
        }));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _repo.GetProductAsync(id);
        if (product == null) return NotFound();

        var reviews = await _repo.GetReviewsAsync(productId: id);
        var related = (await _repo.GetProductsAsync(maDanhMuc: product.MaDanhMuc, onlyActive: true))
            .Where(p => p.MaSanPham != id)
            .Take(4)
            .ToList();
        if (related.Count < 4)
        {
            var others = (await _repo.GetProductsAsync(onlyActive: true))
                .Where(p => p.MaSanPham != id && related.All(r => r.MaSanPham != p.MaSanPham))
                .Take(4 - related.Count);
            related.AddRange(others);
        }

        return View(new ProductDetailPageViewModel
        {
            SanPham = product,
            DanhGias = reviews,
            SanPhamTuongTu = related
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
