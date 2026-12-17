using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Controllers;

public class DonHangController : Controller
{
    private readonly FurnitureRepository _repo;

    public DonHangController(FurnitureRepository repo)
    {
        _repo = repo;
    }

    public IActionResult Index(string? soDienThoai, int? maDonHang)
    {
        var vm = new OrderHistoryViewModel
        {
            SoDienThoai = soDienThoai,
            MaDonHang = maDonHang
        };

        if (!string.IsNullOrWhiteSpace(soDienThoai) || (maDonHang.HasValue && maDonHang > 0))
        {
            vm.DonHangs = _repo.GetOrders(soDienThoai, maDonHang);
        }
        else
        {
            // Hiển thị một số đơn hàng gần nhất để dễ tra cứu thử
            vm.DonHangs = _repo.GetOrders().Take(5).ToList();
        }

        return View(vm);
    }

    public IActionResult ChiTiet(int id)
    {
        var dh = _repo.GetOrderById(id);
        if (dh == null) return NotFound();
        return View(dh);
    }
}
