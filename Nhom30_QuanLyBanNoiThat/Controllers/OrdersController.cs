using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly FurnitureRepository _repo;
    private readonly AuthService _auth;
    private readonly XmlTechService _xml;

    public OrdersController(FurnitureRepository repo, AuthService auth, XmlTechService xml)
    {
        _repo = repo;
        _auth = auth;
        _xml = xml;
    }

    public async Task<IActionResult> Index(string? q, byte? status)
    {
        ViewBag.Keyword = q;
        ViewBag.Status = status;
        var list = await GetRoleScopedOrdersAsync(q, status);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q, byte? status)
    {
        var list = await GetRoleScopedOrdersAsync(q, status);
        return Json(list.Select(o => new
        {
            o.MaDonHang,
            o.TenKhachHang,
            o.TenNguoiNhan,
            o.SdtNguoiNhan,
            o.DiaChiGiaoHang,
            o.TongTien,
            tongTienFormatted = o.TongTien.ToString("N0") + " đ",
            o.TrangThaiDon,
            trangThaiLabel = OrderStatusHelper.GetLabel(o.TrangThaiDon),
            badgeClass = OrderStatusHelper.GetBadgeClass(o.TrangThaiDon),
            o.TenNhanVienGiao,
            ngayTao = o.NgayTao.ToString("dd/MM/yyyy HH:mm")
        }));
    }

    private async Task<List<DonHang>> GetRoleScopedOrdersAsync(string? q, byte? status)
    {
        int uid = AuthService.GetCurrentUserId(User);
        if (User.IsInRole(RoleNames.KhachHang))
            return await _repo.GetOrdersAsync(q, status, customerId: uid);
        return await _repo.GetOrdersAsync(q, status);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _repo.GetOrderWithDetailsAsync(id);
        if (order == null) return NotFound();

        int uid = AuthService.GetCurrentUserId(User);
        if (User.IsInRole(RoleNames.KhachHang) && order.MaKhachHang != uid)
            return Forbid();

        var shippers = await _repo.GetUsersAsync(roleFilter: RoleNames.NhanVienGiaoHang);
        var reviews = await _repo.GetReviewsAsync(orderId: id);
        var xmlPreview = await _xml.ExportOrderInvoiceXmlAsync(id);

        return View(new OrderDetailViewModel
        {
            DonHang = order,
            Shippers = shippers.Where(s => s.TrangThai == 1).ToList(),
            ExistingReviews = reviews,
            OrderXmlPreview = xmlPreview
        });
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, byte trangThaiDon, int? maNhanVienGiao, string? returnTo = null)
    {
        try
        {
            int? autoShipper = maNhanVienGiao;
            if (autoShipper == null && trangThaiDon == 3 && !User.IsInRole(RoleNames.QuanTri))
            {
                autoShipper = AuthService.GetCurrentUserId(User);
            }
            await _repo.UpdateOrderStatusAndShipperAsync(id, trangThaiDon, autoShipper);
            TempData["Success"] = $"Đã cập nhật đơn hàng #{id} sang trạng thái '{OrderStatusHelper.GetLabel(trangThaiDon)}'.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Lỗi cập nhật đơn hàng: " + ex.Message;
        }
        if (returnTo == "Dashboard") return RedirectToAction("Index", "Dashboard");
        if (returnTo == "Index") return RedirectToAction(nameof(Index));
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "KhachHang")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelMyOrder(int id)
    {
        int uid = AuthService.GetCurrentUserId(User);
        var ok = await _repo.CancelCustomerOrderAsync(id, uid);
        TempData[ok ? "Success" : "Error"] = ok
            ? $"Đã hủy đơn hàng #{id}."
            : "Chỉ có thể hủy đơn hàng đang ở trạng thái 'Chờ xác nhận'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ExportXml(int id)
    {
        var xml = await _xml.ExportOrderInvoiceXmlAsync(id);
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", $"HoaDon_DonHang_{id}.xml");
    }

    [HttpGet]
    public async Task<IActionResult> ExportInvoiceHtml(int id, bool download = false)
    {
        var xml = await _xml.ExportOrderInvoiceXmlAsync(id);
        var html = _xml.TransformXmlWithXslt(xml, "HoaDon.xsl");
        if (download)
            return File(Encoding.UTF8.GetBytes(html), "text/html", $"HoaDon_DonHang_{id}.html");
        return Content(html, "text/html", Encoding.UTF8);
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpGet]
    public async Task<IActionResult> ExportListXml()
    {
        var xml = await _xml.ExportTableXmlAsync("DonHang");
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", "DanhSachDonHang.xml");
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpGet]
    public async Task<IActionResult> ExportListHtml(bool download = false)
    {
        var xml = await _xml.ExportTableXmlAsync("DonHang");
        var html = _xml.TransformXmlWithXslt(xml, "DonHang.xsl");
        if (download)
            return File(Encoding.UTF8.GetBytes(html), "text/html", "BaoCaoDonHang_XSLT.html");
        return Content(html, "text/html", Encoding.UTF8);
    }

    // ==================== GIO HANG & DAT HANG ====================
    [HttpPost]
    public async Task<IActionResult> AddToCart(int maSanPham, int soLuong = 1, bool buyNow = false)
    {
        var product = await _repo.GetProductAsync(maSanPham);
        if (product == null || product.TrangThai != 1 || product.SoLuongTon <= 0)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !buyNow && !Request.HasFormContentType)
                return Json(new { success = false, message = "Sản phẩm không khả dụng hoặc đã hết hàng." });
            TempData["Error"] = "Sản phẩm không khả dụng hoặc đã hết hàng.";
            return RedirectToAction("Details", "Home", new { id = maSanPham });
        }

        var cart = HttpContext.Session.GetCart();
        var existing = cart.FirstOrDefault(c => c.MaSanPham == maSanPham);
        if (existing != null)
            existing.SoLuong = Math.Min(product.SoLuongTon, existing.SoLuong + Math.Max(1, soLuong));
        else
            cart.Add(new CartItemViewModel
            {
                MaSanPham = product.MaSanPham,
                TenSanPham = product.TenSanPham,
                HinhAnhChinh = product.HinhAnhChinh,
                GiaBan = product.GiaBan,
                SoLuong = Math.Min(product.SoLuongTon, Math.Max(1, soLuong)),
                SoLuongTon = product.SoLuongTon
            });

        HttpContext.Session.SaveCart(cart);

        if (Request.HasFormContentType && Request.Headers["X-Requested-With"] != "XMLHttpRequest")
        {
            if (buyNow) return RedirectToAction(nameof(Checkout));
            TempData["Success"] = $"Đã thêm '{product.TenSanPham}' vào giỏ hàng.";
            return RedirectToAction(nameof(Cart));
        }

        return Json(new { success = true, cartCount = cart.Sum(x => x.SoLuong), message = $"Đã thêm '{product.TenSanPham}' vào giỏ hàng." });
    }

    [HttpGet]
    public IActionResult Cart()
    {
        return View(HttpContext.Session.GetCart());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateCart(int maSanPham, int soLuong)
    {
        var cart = HttpContext.Session.GetCart();
        var item = cart.FirstOrDefault(c => c.MaSanPham == maSanPham);
        if (item != null)
        {
            if (soLuong <= 0) cart.Remove(item);
            else item.SoLuong = Math.Min(item.SoLuongTon, soLuong);
            HttpContext.Session.SaveCart(cart);
        }
        return RedirectToAction(nameof(Cart));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveFromCart(int maSanPham)
    {
        var cart = HttpContext.Session.GetCart();
        cart.RemoveAll(c => c.MaSanPham == maSanPham);
        HttpContext.Session.SaveCart(cart);
        return RedirectToAction(nameof(Cart));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var cart = HttpContext.Session.GetCart();
        if (cart.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng đang trống. Vui lòng chọn sản phẩm trước khi đặt hàng.";
            return RedirectToAction("Index", "Home");
        }

        int uid = AuthService.GetCurrentUserId(User);
        var user = await _auth.GetUserByIdAsync(uid);
        int targetCustId = uid;

        if (!User.IsInRole(RoleNames.KhachHang))
        {
            var customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
            ViewBag.Customers = customers;
            targetCustId = customers.FirstOrDefault()?.MaNguoiDung ?? uid;
        }

        var vouchers = await _repo.GetPromotionsAsync(customerId: targetCustId, onlyValidForCustomer: true);

        return View(new CheckoutViewModel
        {
            Items = cart,
            AvailableVouchers = vouchers,
            TenNguoiNhan = user?.HoTen ?? "",
            SdtNguoiNhan = user?.SoDienThoai ?? "",
            DiaChiGiaoHang = user?.DiaChi ?? "",
            GeneratedItemsXml = XmlTechService.BuildOrderItemsXml(cart)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model, int? selectedCustomerId)
    {
        var cart = HttpContext.Session.GetCart();
        if (cart.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng trống.";
            return RedirectToAction("Index", "Home");
        }

        int customerId = User.IsInRole(RoleNames.KhachHang)
            ? AuthService.GetCurrentUserId(User)
            : (selectedCustomerId ?? 0);

        if (customerId == 0)
        {
            ModelState.AddModelError(string.Empty, "Cần chọn hồ sơ Khách hàng để đặt đơn.");
        }

        var itemsXml = XmlTechService.BuildOrderItemsXml(cart);
        var (valid, xsdErrors) = _xml.ValidateXmlWithXsd(itemsXml, "OrderItems.xsd");
        if (!valid)
        {
            ModelState.AddModelError(string.Empty, "Dữ liệu giỏ hàng không hợp lệ: " + string.Join("; ", xsdErrors));
        }

        if (!ModelState.IsValid)
        {
            model.Items = cart;
            model.GeneratedItemsXml = itemsXml;
            model.AvailableVouchers = await _repo.GetPromotionsAsync(customerId: customerId, onlyValidForCustomer: true);
            if (!User.IsInRole(RoleNames.KhachHang))
                ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
            return View(model);
        }

        try
        {
            int newOrderId = await _repo.PlaceOrderXmlAsync(
                customerId,
                model.TenNguoiNhan,
                model.SdtNguoiNhan,
                model.DiaChiGiaoHang,
                itemsXml,
                model.MaCode);

            HttpContext.Session.ClearCart();
            return RedirectToAction(nameof(OrderSuccess), new { id = newOrderId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi đặt hàng: " + ex.Message);
            model.Items = cart;
            model.GeneratedItemsXml = itemsXml;
            model.AvailableVouchers = await _repo.GetPromotionsAsync(customerId: customerId, onlyValidForCustomer: true);
            if (!User.IsInRole(RoleNames.KhachHang))
                ViewBag.Customers = await _repo.GetUsersAsync(roleFilter: RoleNames.KhachHang);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> OrderSuccess(int id)
    {
        var order = await _repo.GetOrderWithDetailsAsync(id);
        if (order == null) return NotFound();
        return View(order);
    }
}
