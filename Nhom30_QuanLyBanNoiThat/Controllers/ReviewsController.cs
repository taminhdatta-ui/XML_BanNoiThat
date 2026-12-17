using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nhom30_QuanLyBanNoiThat.Models;
using Nhom30_QuanLyBanNoiThat.Services;

namespace Nhom30_QuanLyBanNoiThat.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly FurnitureRepository _repo;
    private readonly XmlTechService _xml;

    public ReviewsController(FurnitureRepository repo, XmlTechService xml)
    {
        _repo = repo;
        _xml = xml;
    }

    [Authorize(Roles = "QuanTri")]
    [HttpGet]
    public async Task<IActionResult> ExportXml()
    {
        var xml = await _xml.ExportTableXmlAsync("DanhGia");
        return File(Encoding.UTF8.GetBytes(xml), "application/xml", "DanhGia.xml");
    }

    [Authorize(Roles = "QuanTri")]
    [HttpGet]
    public async Task<IActionResult> ExportHtml()
    {
        var xml = await _xml.ExportTableXmlAsync("DanhGia");
        var html = _xml.TransformXmlWithXslt(xml, "DanhGia.xsl");
        return Content(html, "text/html", Encoding.UTF8);
    }

    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Keyword = q;
        return View(await _repo.GetReviewsAsync(q));
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q)
    {
        var list = await _repo.GetReviewsAsync(q);
        return Json(list.Select(r => new
        {
            r.MaDanhGia,
            r.MaSanPham,
            r.TenSanPham,
            r.TenKhachHang,
            r.MaDonHang,
            r.SoSao,
            r.BinhLuan,
            ngayTao = r.NgayTao.ToString("dd/MM/yyyy HH:mm")
        }));
    }

    [Authorize(Roles = "KhachHang")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int maSanPham, int maDonHang, byte soSao, string? binhLuan)
    {
        int khId = AuthService.GetCurrentUserId(User);
        try
        {
            await _repo.CreateReviewAsync(maSanPham, khId, maDonHang, soSao, binhLuan);
            TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá! (Hệ thống tự động tặng Voucher khi bạn đạt mốc 3, 6, 9... đánh giá).";
        }
        catch (Exception ex)
        {
            TempData["Error"] = "Không thể gửi đánh giá: " + ex.Message;
        }
        return RedirectToAction("Details", "Orders", new { id = maDonHang });
    }

    [Authorize(Roles = "QuanTri,ChuShop")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _repo.DeleteReviewAsync(id);
        TempData["Success"] = "Đã xóa đánh giá.";
        return RedirectToAction(nameof(Index));
    }
}
