using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;

[Area("Admin")]
[AdminAuthorize]
public class BlogsController : Controller
{
    private readonly HakudaContext _context;

    public BlogsController(HakudaContext context)
    {
        _context = context;
    }

    // GET: Admin/Blogs
    public async Task<IActionResult> Index()
    {
        var items = await _context.TbBlogs.Include(m => m.Category).OrderByDescending(m => m.CreatedDate).ToListAsync();
        return View(items);
    }

    // GET: Admin/Blogs/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbBlogs.Include(m => m.Category).FirstOrDefaultAsync(m => m.BlogId == id);
        if (item == null) return NotFound();
        return View(item);
    }

    // GET: Admin/Blogs/Create
    public IActionResult Create()
    {
        ViewData["CategoryId"] = new SelectList(_context.TbCategories, "CategoryId", "Title");
        return View(new TbBlog() { IsActive = true });
    }

    // POST: Admin/Blogs/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Alias,CategoryId,Image,Description,Detail,SeoTitle,SeoDescription,SeoKeywords,IsActive")] TbBlog model)
    {
        if (ModelState.IsValid)
        {
            if (string.IsNullOrWhiteSpace(model.Alias))
                model.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(model.Title);
            model.CreatedDate = DateTime.Now;
            model.CreatedBy = HttpContext.Session.GetString("Username");
            model.AccountId = HttpContext.Session.GetInt32("AccountId");
            _context.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["CategoryId"] = new SelectList(_context.TbCategories, "CategoryId", "Title", model.CategoryId);
        return View(model);
    }

    // GET: Admin/Blogs/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbBlogs.FindAsync(id);
        if (item == null) return NotFound();
        ViewData["CategoryId"] = new SelectList(_context.TbCategories, "CategoryId", "Title", item.CategoryId);
        return View(item);
    }

    // POST: Admin/Blogs/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormCollection form)
    {
        var entity = await _context.TbBlogs.FindAsync(id);
        if (entity == null) return NotFound();

        if (await TryUpdateModelAsync<TbBlog>(entity, "", m => m.Title, m => m.Alias, m => m.CategoryId, m => m.Image, m => m.Description, m => m.Detail, m => m.SeoTitle, m => m.SeoDescription, m => m.SeoKeywords, m => m.IsActive))
        {
            if (string.IsNullOrWhiteSpace(entity.Alias))
                entity.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(entity.Title);
            entity.ModifiedDate = DateTime.Now;
            entity.ModifiedBy = HttpContext.Session.GetString("Username");
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["CategoryId"] = new SelectList(_context.TbCategories, "CategoryId", "Title", entity.CategoryId);
        return View(entity);
    }

    // GET: Admin/Blogs/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbBlogs.Include(m => m.Category).FirstOrDefaultAsync(m => m.BlogId == id);
        if (item == null) return NotFound();
        return View(item);
    }

    // POST: Admin/Blogs/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _context.TbBlogs.FindAsync(id);
        if (item != null)
        {
            _context.TbBlogs.Remove(item);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
