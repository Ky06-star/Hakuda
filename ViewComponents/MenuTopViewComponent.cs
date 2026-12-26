using Hakuda.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.ViewComponents;

// Bài thực hành 4: hiển thị menu từ bảng tb_Menu
public class MenuTopViewComponent : ViewComponent
{
    private readonly HakudaContext _context;

    public MenuTopViewComponent(HakudaContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var items = _context.TbMenus.Where(m => (bool)m.IsActive)
            .OrderBy(m => m.Position).ToList();
        return await Task.FromResult<IViewComponentResult>(View(items));
    }
}
