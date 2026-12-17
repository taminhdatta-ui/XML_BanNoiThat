using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize]
public class ChatbotController : Controller
{
    private readonly FurnitureRepository _repo;

    public ChatbotController(FurnitureRepository repo)
    {
        _repo = repo;
    }

    public async Task<IActionResult> Index()
    {
        int? uid = User.Identity?.IsAuthenticated == true && User.IsInRole(RoleNames.KhachHang)
            ? AuthService.GetCurrentUserId(User)
            : null;
        var messages = await _repo.GetChatHistoryAsync(uid, 80);
        return View(messages);
    }

    [HttpPost]
    public async Task<IActionResult> Ask(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return Json(new { success = false, error = "Vui lòng nhập nội dung câu hỏi." });

        int? uid = User.Identity?.IsAuthenticated == true ? AuthService.GetCurrentUserId(User) : null;
        await _repo.SaveChatMessageAsync(uid, "USER", message);

        var products = await _repo.GetProductsAsync(onlyActive: true);
        var lower = message.ToLowerInvariant();

        SanPham? matched = products.FirstOrDefault(p =>
            lower.Contains(p.TenSanPham.ToLowerInvariant()) ||
            (!string.IsNullOrEmpty(p.TenDanhMuc) && lower.Contains(p.TenDanhMuc.ToLowerInvariant())));

        if (matched == null)
        {
            var tokens = lower.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                              .Where(t => t.Length >= 2)
                              .ToList();
            matched = products.FirstOrDefault(p =>
                tokens.Any(t => p.TenSanPham.ToLowerInvariant().Contains(t)
                             || (p.TenDanhMuc?.ToLowerInvariant().Contains(t) ?? false)
                             || (p.MoTa?.ToLowerInvariant().Contains(t) ?? false)));
        }

        string reply;
        if (matched != null)
        {
            reply = $"Nội Thất Nguyễn Phát gợi ý cho bạn mẫu \"{matched.TenSanPham}\" ({matched.TenDanhMuc}) với giá {matched.GiaBan:N0} đ (còn {matched.SoLuongTon} sản phẩm tại kho). Bạn có thể xem chi tiết hoặc đặt mua ngay!";
        }
        else if (lower.Contains("voucher") || lower.Contains("giảm giá") || lower.Contains("khuyến mãi"))
        {
            reply = "Hiện tại shop đang có mã WELCOME10 (giảm 10%) và NOITHAT500K (giảm 500.000đ). Ngoài ra khách hàng đánh giá đủ mốc 3, 6, 9... sản phẩm sẽ được tự động tặng Voucher tri ân riêng!";
        }
        else
        {
            matched = products.FirstOrDefault();
            reply = matched != null
                ? $"Chào bạn! Bạn có thể hỏi theo tên phòng hoặc loại nội thất (Sofa, Bàn ăn, Giường ngủ, Tủ quần áo, Bàn làm việc). Gợi ý nổi bật hôm nay: {matched.TenSanPham} - {matched.GiaBan:N0} đ."
                : "Chào bạn! Shop sẵn sàng tư vấn các mẫu nội thất và hỗ trợ đặt hàng XML nhanh chóng.";
        }

        await _repo.SaveChatMessageAsync(uid, "BOT", reply, matched?.MaSanPham);

        return Json(new
        {
            success = true,
            userMessage = message,
            botReply = reply,
            product = matched == null ? null : new
            {
                matched.MaSanPham,
                matched.TenSanPham,
                giaBan = matched.GiaBan.ToString("N0") + " đ",
                matched.Model3D
            }
        });
    }

    [Authorize(Roles = "QuanTri,ChuShop,NhanVienKho,NhanVienGiaoHang")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StaffReply(int? targetUserId, string replyContent, int? suggestedProductId)
    {
        if (!string.IsNullOrWhiteSpace(replyContent))
        {
            await _repo.SaveChatMessageAsync(targetUserId, "STAFF", replyContent, suggestedProductId);
            TempData["Success"] = "Đã gửi phản hồi nhân viên.";
        }
        return RedirectToAction(nameof(Index));
    }
}
