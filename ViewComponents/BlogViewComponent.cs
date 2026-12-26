using Hakuda.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.ViewComponents;

// Bài thực hành 5: hiển thị blog từ bảng tb_Blog
public class BlogViewComponent : ViewComponent
{
    private readonly HakudaContext _context;

    public BlogViewComponent(HakudaContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync(int take = 4)
    {
        var items = _context.TbBlogs.Where(m => (bool)m.IsActive)
            .OrderByDescending(m => m.CreatedDate).ThenByDescending(m => m.BlogId).Take(take).ToList();
        return await Task.FromResult<IViewComponentResult>(View(items));
    }
}
