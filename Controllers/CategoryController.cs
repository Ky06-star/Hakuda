using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;


public class CategoryController : Controller
{
    private readonly HakudaContext _context;
    private const int PageSize = 16;

    public CategoryController(HakudaContext context)
    {
        _context = context;
    }

    [Route("/collection/{alias}")]
    public async Task<IActionResult> Index(string alias, int page = 1, string sort = "default", string price = "",
        string brand = "", string type = "")
    {
        var q = _context.TbProducts.Include(p => p.CategoryProduct).Where(p => p.IsActive);
        string title;

        switch (alias)
        {
            case "all": title = "Tất cả sản phẩm"; break;
            case "pre-order": title = "Hàng Pre-Order"; q = q.Where(p => p.IsPreOrder); break;
            case "flash-sale": title = "Flash sale"; q = q.Where(p => p.PriceSale > 0); break;
            case "san-pham-noi-bat": title = "Sản phẩm nổi bật"; q = q.Where(p => p.IsBestSeller); break;
            default:
                var cats = await _context.TbProductCategories.Where(c => c.IsActive).ToListAsync();
                var cat = cats.FirstOrDefault(c => c.Alias == alias);
                if (cat == null) return NotFound();
                q = new CategoryMatch(cat, cats).Apply(q);
                title = cat.Title;
                break;
        }

        var model = await BuildAsync(q, title, alias, null, page, sort, price, brand, type);
        return View("Index", model);
    }

    [Route("/tim-kiem")]
    public async Task<IActionResult> Search(string query, int page = 1, string sort = "default", string price = "",
        string brand = "", string type = "")
    {
        query = (query ?? "").Trim();
        var q = _context.TbProducts.Include(p => p.CategoryProduct).Where(p => p.IsActive);
        if (query.Length > 0)
        {
            q = q.Where(p => p.Title.Contains(query) || p.Sku.Contains(query) || p.Brand.Contains(query));
        }
        var model = await BuildAsync(q, "Kết quả tìm kiếm", "search", query, page, sort, price, brand, type);
        return View("Index", model);
    }

    private async Task<ProductListViewModel> BuildAsync(IQueryable<TbProduct> q, string title, string alias, string query,
        int page, string sort, string price, string brand, string type)
    {
        // lọc theo khoảng giá: "min-max" (max = 0 nghĩa là không giới hạn)
        if (!string.IsNullOrEmpty(price) && price.Contains('-'))
        {
            var parts = price.Split('-');
            if (int.TryParse(parts[0], out var min) && int.TryParse(parts[1], out var max))
            {
                q = q.Where(p => (p.PriceSale > 0 ? p.PriceSale : p.Price) >= min);
                if (max > 0) q = q.Where(p => (p.PriceSale > 0 ? p.PriceSale : p.Price) <= max);
            }
        }

        // Lọc theo thương hiệu, loại sản phẩm (khi bấm vào các mục này ở trang chi tiết sản phẩm)
        brand = brand?.Trim();
        type = type?.Trim();
        if (!string.IsNullOrEmpty(brand)) q = q.Where(p => p.Brand == brand);
        if (!string.IsNullOrEmpty(type)) q = q.Where(p => p.ProductType == type);

        switch (sort)
        {
            case "alpha-asc": q = q.OrderBy(p => p.Title); break;
            case "alpha-desc": q = q.OrderByDescending(p => p.Title); break;
            case "price-asc": q = q.OrderBy(p => p.PriceSale > 0 ? p.PriceSale : p.Price); break;
            case "price-desc": q = q.OrderByDescending(p => p.PriceSale > 0 ? p.PriceSale : p.Price); break;
            default: q = q.OrderByDescending(p => p.ProductId); break;
        }

        if (page < 1) page = 1;
        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

        return new ProductListViewModel
        {
            Title = title,
            Alias = alias,
            Query = query,
            Products = items,
            Page = page,
            PageSize = PageSize,
            TotalItems = total,
            Sort = sort,
            Price = price,
            Brand = brand,
            ProductType = type
        };
    }
}
