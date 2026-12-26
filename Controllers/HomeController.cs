using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;

public class HomeController : Controller
{
    private readonly HakudaContext _context;

    public HomeController(HakudaContext context)
    {
        _context = context;
    }

   
    public async Task<IActionResult> Index()
    {
        var cats = await _context.TbProductCategories.Where(c => c.IsActive).OrderBy(c => c.Position).ToListAsync();
        var boxes = new List<CategoryBox>();
        // Danh mục cha "Thương hiệu" chỉ để nhóm các hãng, không hiện thành ô trên trang chủ
        foreach (var cat in cats.Where(c => c.ParentId == null && c.Alias != CategoryMatch.BrandRootAlias).Take(5))
        {
            var q = new CategoryMatch(cat, cats).Apply(_context.TbProducts.Where(p => p.IsActive));
            boxes.Add(new CategoryBox
            {
                Category = cat,
                Count = await q.CountAsync(),
                Products = await q.OrderByDescending(p => p.ProductId).Take(4).Select(ProductCard.Columns).ToListAsync()
            });
        }
        ViewBag.categoryBoxes = boxes;
        return View();
    }

    // Nội dung các tab sản phẩm (theme gọi AJAX: /home/tab/{group}/{key}?view=ajaxload)
    [HttpGet("/home/tab/{group}/{key}")]
    public IActionResult Tab(string group, string key)
    {
        var map = new Dictionary<string, string>
        {
            { "motor-nuclear", "brand:motor-nuclear" },
            { "inera-snaa", "brand:inera-snaa" },
            { "bandai", "brand:bandai" },
            { "phu-kien", "cat:phu-kien" },
            { "dung-cu-bandai", "cat:dung-cu:Bandai" },
            { "dung-cu-khac", "cat:dung-cu" },
        };
        if (!map.ContainsKey(key)) return NotFound();
        ViewBag.Group = group == "three" ? "three" : "first";
        ViewBag.Type = map[key];
        ViewBag.Wrapper = "swiper-slide";
        return PartialView("_TabAjax");
    }

    [HttpGet("/not-found")]
    public IActionResult NotFoundPage()
    {
        return View("NotFound");
    }

    public IActionResult Error()
    {
        return View();
    }
}
