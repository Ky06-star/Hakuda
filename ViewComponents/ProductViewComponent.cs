using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.ViewComponents;

// Bài thực hành 5, 6: hiển thị product từ bảng tb_Product
// type: bestseller | preorder | new | sale | brand:<key> | cat:<alias>[:<từ khoá>]
public class ProductViewComponent : ViewComponent
{
    private readonly HakudaContext _context;

    public ProductViewComponent(HakudaContext context)
    {
        _context = context;
    }

    private static readonly Dictionary<string, string[]> Brands = new Dictionary<string, string[]>
    {
        { "motor-nuclear", new[] { "Motor Nuclear", "MNP-" } },
        { "inera-snaa", new[] { "SNAA", "INERA" } },
        { "bandai", new[] { "Bandai" } },
    };

    public async Task<IViewComponentResult> InvokeAsync(string type = "all", int take = 10,
        string wrapper = "col-xl-15 col-lg-3 col-md-4 col-sm-6 col-xs-12 swiper-slide")
    {
        var q = _context.TbProducts.Where(m => (bool)m.IsActive);

        switch (type)
        {
            case "bestseller": q = q.Where(m => m.IsBestSeller); break;
            case "preorder": q = q.Where(m => m.IsPreOrder); break;
            case "new": q = q.Where(m => m.IsNew); break;
            case "sale": q = q.Where(m => m.PriceSale > 0); break;
        }

        // Lọc và giới hạn số lượng ngay trong SQL (cột Title không phân biệt hoa thường)
        if (type.StartsWith("brand:"))
        {
            var key = type.Substring(6);
            if (Brands.TryGetValue(key, out var words))
            {
                q = q.Where(m => words.Any(w => m.Title.Contains(w) || m.Brand.Contains(w)));
            }
        }
        else if (type.StartsWith("cat:"))
        {
            var parts = type.Split(':');
            var alias = parts[1];
            var cats = await _context.TbProductCategories.ToListAsync();
            var root = cats.FirstOrDefault(c => c.Alias == alias);
            if (root != null)
            {
                var ids = CategoryMatch.Tree(root, cats).Select(c => c.CategoryProductId).ToList();
                q = q.Where(m => m.CategoryProductId != null && ids.Contains(m.CategoryProductId.Value));
            }
            if (parts.Length > 2)
            {
                var kw = parts[2];
                q = q.Where(m => m.Title.Contains(kw));
            }
        }

        var list = await q.OrderByDescending(m => m.ProductId).Take(take).Select(ProductCard.Columns).ToListAsync();
        var model = new ProductListComponentModel { Products = list, Wrapper = wrapper };
        return View(model);
    }
}
