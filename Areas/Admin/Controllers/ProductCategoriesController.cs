using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;

[Area("Admin")]
[AdminAuthorize]
public class ProductCategoriesController : Controller
{
    private readonly HakudaContext _context;

    public ProductCategoriesController(HakudaContext context)
    {
        _context = context;
    }

   
    public async Task<IActionResult> Index()
    {
        var cats = await _context.TbProductCategories.OrderBy(m => m.Position).ThenBy(m => m.CategoryProductId).ToListAsync();
        // chỉ lấy 3 cột cần để đếm, không nạp cột Detail rất dài
        var products = await _context.TbProducts
            .Select(p => new TbProduct { CategoryProductId = p.CategoryProductId, Brand = p.Brand, ProductType = p.ProductType }).ToListAsync();

        var rows = new List<CategoryRow>();
        var added = new HashSet<int>();
        // Danh mục con đứng ngay dưới danh mục cha
        void AddRow(TbProductCategory c, TbProductCategory parent, int level)
        {
            if (!added.Add(c.CategoryProductId)) return;
            var match = new CategoryMatch(c, cats);
            var own = products.Where(match.Contains).ToList();
            rows.Add(new CategoryRow
            {
                Category = c, ParentTitle = parent?.Title, Level = level, ProductCount = own.Count,
                Brands = CountBy(own.Select(p => p.Brand)), ProductTypes = CountBy(own.Select(p => p.ProductType))
            });
            foreach (var child in cats.Where(x => x.ParentId == c.CategoryProductId)) AddRow(child, c, level + 1);
        }
        foreach (var c in cats.Where(c => c.ParentId == null || cats.All(x => x.CategoryProductId != c.ParentId))) AddRow(c, null, 0);
        foreach (var c in cats) AddRow(c, cats.Find(x => x.CategoryProductId == c.ParentId), 0);   // danh mục cha - con trỏ vòng vào nhau
        return View(rows);
    }

    private static List<string> CountBy(IEnumerable<string> values)
    {
        return values.Where(v => !string.IsNullOrEmpty(v)).GroupBy(v => v, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => $"{g.Key} ({g.Count()})").ToList();
    }

    // Dữ liệu cho form: danh sách danh mục cha và gợi ý thương hiệu, loại sản phẩm
    private async Task LoadFormAsync(int? selfId, int? parentId)
    {
        var parents = await _context.TbProductCategories.Where(c => c.CategoryProductId != selfId).OrderBy(c => c.Position).ToListAsync();
        ViewData["ParentList"] = new SelectList(parents, "CategoryProductId", "Title", parentId);
        ViewBag.Brands = await _context.TbProducts.Where(p => p.Brand != null && p.Brand != "").Select(p => p.Brand).Distinct().OrderBy(x => x).ToListAsync();
        ViewBag.ProductTypes = await _context.TbProducts.Where(p => p.ProductType != null && p.ProductType != "").Select(p => p.ProductType).Distinct().OrderBy(x => x).ToListAsync();
    }

   
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbProductCategories.FirstOrDefaultAsync(m => m.CategoryProductId == id);
        if (item == null) return NotFound();
        ViewBag.ParentTitle = await _context.TbProductCategories.Where(c => c.CategoryProductId == item.ParentId).Select(c => c.Title).FirstOrDefaultAsync();
        return View(item);
    }

    
    public async Task<IActionResult> Create()
    {
        await LoadFormAsync(null, null);
        return View(new TbProductCategory() { IsActive = true });
    }

   
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Alias,Description,Icon,Position,ParentId,Brand,ProductType,IsActive")] TbProductCategory model)
    {
        if (ModelState.IsValid)
        {
            if (string.IsNullOrWhiteSpace(model.Alias))
                model.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(model.Title);
            model.Brand = model.Brand?.Trim();
            model.ProductType = model.ProductType?.Trim();
            model.CreatedDate = DateTime.Now;
            model.CreatedBy = HttpContext.Session.GetString("Username");
            _context.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await LoadFormAsync(null, model.ParentId);
        return View(model);
    }

    
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbProductCategories.FindAsync(id);
        if (item == null) return NotFound();
        await LoadFormAsync(id, item.ParentId);
        return View(item);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormCollection form)
    {
        var entity = await _context.TbProductCategories.FindAsync(id);
        if (entity == null) return NotFound();

        if (await TryUpdateModelAsync<TbProductCategory>(entity, "", m => m.Title, m => m.Alias, m => m.Description, m => m.Icon, m => m.Position, m => m.ParentId, m => m.Brand, m => m.ProductType, m => m.IsActive))
        {
            if (string.IsNullOrWhiteSpace(entity.Alias))
                entity.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(entity.Title);
            entity.Brand = entity.Brand?.Trim();
            entity.ProductType = entity.ProductType?.Trim();
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await LoadFormAsync(id, entity.ParentId);
        return View(entity);
    }

    
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbProductCategories.FirstOrDefaultAsync(m => m.CategoryProductId == id);
        if (item == null) return NotFound();
        return View(item);
    }

    
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _context.TbProductCategories.FindAsync(id);
        if (item != null)
        {
            // Danh mục còn sản phẩm hoặc danh mục con thì không xoá (cơ sở dữ liệu cũng chặn) -> báo lý do
            int products = await _context.TbProducts.CountAsync(p => p.CategoryProductId == id);
            int children = await _context.TbProductCategories.CountAsync(c => c.ParentId == id);
            if (products > 0 || children > 0)
            {
                string reason = products > 0 && children > 0 ? $"{products} sản phẩm và {children} danh mục con"
                    : products > 0 ? $"{products} sản phẩm" : $"{children} danh mục con";
                TempData["CateMsg"] = $"Không thể xoá \"{item.Title}\" vì còn {reason}. Hãy chuyển sang danh mục khác trước, hoặc bấm Sửa và bỏ tick \"Hiện\" để ẩn danh mục.";
                return RedirectToAction(nameof(Index));
            }
            _context.TbProductCategories.Remove(item);
            await _context.SaveChangesAsync();
            TempData["CateMsg"] = $"Đã xoá danh mục \"{item.Title}\".";
        }
        return RedirectToAction(nameof(Index));
    }
}
