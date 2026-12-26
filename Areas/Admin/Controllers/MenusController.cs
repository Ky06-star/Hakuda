using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;

[Area("Admin")]
[AdminAuthorize]
public class MenusController : Controller
{
    private readonly HakudaContext _context;

    public MenusController(HakudaContext context)
    {
        _context = context;
    }

    // GET: Admin/Menus
    public async Task<IActionResult> Index()
    {
        var items = await _context.TbMenus.OrderBy(m => m.Position).ToListAsync();
        return View(items);
    }

    // GET: Admin/Menus/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbMenus.FirstOrDefaultAsync(m => m.MenuId == id);
        if (item == null) return NotFound();
        return View(item);
    }

    // GET: Admin/Menus/Create
    public IActionResult Create()
    {
        return View(new TbMenu() { IsActive = true });
    }

    // POST: Admin/Menus/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Alias,Description,Levels,ParentId,Position,IsActive")] TbMenu model)
    {
        if (ModelState.IsValid)
        {
            if (string.IsNullOrWhiteSpace(model.Alias))
                model.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(model.Title);
            model.CreatedDate = DateTime.Now;
            model.CreatedBy = HttpContext.Session.GetString("Username");
            _context.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(model);
    }

    // GET: Admin/Menus/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbMenus.FindAsync(id);
        if (item == null) return NotFound();
        return View(item);
    }

    // POST: Admin/Menus/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, IFormCollection form)
    {
        var entity = await _context.TbMenus.FindAsync(id);
        if (entity == null) return NotFound();

        if (await TryUpdateModelAsync<TbMenu>(entity, "", m => m.Title, m => m.Alias, m => m.Description, m => m.Levels, m => m.ParentId, m => m.Position, m => m.IsActive))
        {
            if (string.IsNullOrWhiteSpace(entity.Alias))
                entity.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(entity.Title);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(entity);
    }

    // GET: Admin/Menus/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbMenus.FirstOrDefaultAsync(m => m.MenuId == id);
        if (item == null) return NotFound();
        return View(item);
    }

    // POST: Admin/Menus/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _context.TbMenus.FindAsync(id);
        if (item != null)
        {
            _context.TbMenus.Remove(item);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
