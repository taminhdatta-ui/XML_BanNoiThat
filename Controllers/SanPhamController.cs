using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Data;
using Website_BánNộiThất_XML.Models;

namespace Website_BánNộiThất_XML.Controllers;

public class SanPhamController : Controller
{
    private readonly FurnitureRepository _repo;

    public SanPhamController(FurnitureRepository repo)
    {
        _repo = repo;
    }

    public IActionResult Index([FromQuery] ProductFilterModel filter)
    {
        var (materials, colors) = _repo.GetDistinctAttributes();
        var vm = new ProductListViewModel
        {
            Filter = filter,
            SanPhams = _repo.GetProducts(filter),
            DanhMucs = _repo.GetCategories(),
            ChatLieus = materials,
            MauSacs = colors
        };
        return View(vm);
    }

    public IActionResult ChiTiet(int id)
    {
        var sp = _repo.GetProductById(id);
        if (sp == null) return NotFound();

        var vm = new ProductDetailViewModel
        {
            SanPham = sp,
            SanPhamLienQuan = _repo.GetRelatedProducts(id, sp.MaDanhMuc, 4)
        };
        return View(vm);
    }
}
