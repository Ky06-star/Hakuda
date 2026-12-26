using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;


[Area("Admin")]
[AdminAuthorize]
public class ContactsController : Controller
{
    private readonly HakudaContext _context;

    public ContactsController(HakudaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _context.TbContacts.OrderByDescending(c => c.CreatedDate).ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbContacts.FindAsync(id);
        if (item == null) return NotFound();
        item.IsRead = 1;
        await _context.SaveChangesAsync();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.TbContacts.FindAsync(id);
        if (item != null)
        {
            _context.TbContacts.Remove(item);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
