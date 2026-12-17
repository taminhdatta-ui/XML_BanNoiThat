using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Controllers;

public class GioHangController : Controller
{
    private const string CartKey = "NPF_CART";
    private readonly FurnitureRepository _repo;

    public GioHangController(FurnitureRepository repo)
    {
        _repo = repo;
    }

    public IActionResult Index()
    {
        return View(GetCart());
    }

    [HttpPost]
    public IActionResult Them(int maSanPham, int soLuong = 1, bool buyNow = false)
    {
        var sp = _repo.GetProductById(maSanPham);
        if (sp == null) return NotFound();

        if (soLuong < 1) soLuong = 1;
        var cart = GetCart();
        var existing = cart.FirstOrDefault(x => x.MaSanPham == maSanPham);
        if (existing != null)
        {
            existing.SoLuong = Math.Min(existing.SoLuong + soLuong, Math.Max(1, sp.SoLuongTon));
        }
        else
        {
            cart.Add(new CartItem
            {
                MaSanPham = sp.MaSanPham,
                TenSanPham = sp.TenSanPham,
                HinhAnh = sp.HinhAnh,
                ChatLieu = sp.ChatLieu,
                MauSac = sp.MauSac,
                GiaBan = sp.GiaBan,
                SoLuong = Math.Min(soLuong, Math.Max(1, sp.SoLuongTon))
            });
        }
        SaveCart(cart);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return Json(new { ok = true, count = cart.Sum(x => x.SoLuong), message = $"Đã thêm '{sp.TenSanPham}' vào giỏ hàng." });
        }

        if (buyNow) return RedirectToAction(nameof(ThanhToan));
        TempData["Success"] = $"Đã thêm '{sp.TenSanPham}' vào giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult CapNhat(int maSanPham, int soLuong)
    {
        var cart = GetCart();
        var item = cart.FirstOrDefault(x => x.MaSanPham == maSanPham);
        if (item != null)
        {
            if (soLuong <= 0) cart.Remove(item);
            else item.SoLuong = soLuong;
            SaveCart(cart);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Xoa(int maSanPham)
    {
        var cart = GetCart();
        cart.RemoveAll(x => x.MaSanPham == maSanPham);
        SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ThanhToan()
    {
        var cart = GetCart();
        if (cart.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng đang trống. Vui lòng chọn sản phẩm trước khi đặt hàng.";
            return RedirectToAction("Index", "SanPham");
        }
        return View(new CheckoutViewModel { Items = cart });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ThanhToan(CheckoutViewModel model)
    {
        var cart = GetCart();
        model.Items = cart;

        if (!ModelState.IsValid)
            return View(model);

        var (ok, maDonHang, error) = _repo.PlaceOrder(model);
        if (!ok)
        {
            ModelState.AddModelError("", error ?? "Không thể đặt hàng.");
            return View(model);
        }

        HttpContext.Session.Remove(CartKey);
        return RedirectToAction(nameof(DatHangThanhCong), new { id = maDonHang });
    }

    public IActionResult DatHangThanhCong(int id)
    {
        var dh = _repo.GetOrderById(id);
        if (dh == null) return NotFound();
        return View(dh);
    }

    private List<CartItem> GetCart()
    {
        var json = HttpContext.Session.GetString(CartKey);
        if (string.IsNullOrEmpty(json)) return new List<CartItem>();
        return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
    }

    private void SaveCart(List<CartItem> cart)
    {
        HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));
    }
}
