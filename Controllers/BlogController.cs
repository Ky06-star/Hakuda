using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;

public class BlogController : Controller
{
    private readonly HakudaContext _context;
    private const int PageSize = 8;

    private readonly AttemptLimiter _limiter;

    public BlogController(HakudaContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    [Route("/tin-tuc")]
    public async Task<IActionResult> Index(int page = 1)
    {
        if (page < 1) page = 1;
        var q = _context.TbBlogs.Where(b => b.IsActive);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(b => b.CreatedDate).ThenByDescending(b => b.BlogId)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        ViewBag.Page = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize);
        return View(items);
    }

    // Bài thực hành 8: chi tiết bài viết
    [Route("/blog/{alias}-{id:int}.html")]
    public async Task<IActionResult> Details(string alias, int id)
    {
        var blog = await _context.TbBlogs.FirstOrDefaultAsync(m => m.BlogId == id && m.IsActive);
        if (blog == null)
        {
            return NotFound();
        }
        ViewBag.blogComment = await _context.TbBlogComments
            .Where(i => i.BlogId == id && i.IsActive).OrderByDescending(i => i.CreatedDate).ToListAsync();
        ViewBag.blogRelated = await _context.TbBlogs
            .Where(i => i.BlogId != id && i.IsActive).OrderByDescending(i => i.CreatedDate).Take(4).ToListAsync();
        return View(blog);
    }

    [HttpPost("/blog/comment")]
    public async Task<IActionResult> AddComment(int blogId, string name, string email, string detail)
    {
        var blog = await _context.TbBlogs.FindAsync(blogId);
        if (blog == null) return NotFound();
        if (!InputCheck.IsText(name, 50) || !InputCheck.IsText(detail, 200)
            || (!string.IsNullOrEmpty(email) && !InputCheck.IsEmail(email, 50)))
        {
            TempData["ReviewMsg"] = "Bình luận chưa được gửi. Vui lòng nhập họ tên (tối đa 50 ký tự), nội dung (tối đa 200 ký tự) và email hợp lệ nếu có.";
        }
        else if (!_limiter.TryUse("review:" + HttpContext.Connection.RemoteIpAddress, 5, 10))
        {
            TempData["ReviewMsg"] = "Bạn gửi quá nhiều lần. Vui lòng thử lại sau ít phút.";
        }
        else
        {
            _context.TbBlogComments.Add(new TbBlogComment
            {
                BlogId = blogId, Name = name, Email = email, Detail = detail,
                CreatedDate = DateTime.Now, IsActive = false   // chờ quản trị viên duyệt
            });
            await _context.SaveChangesAsync();
            TempData["ReviewMsg"] = "Cảm ơn bạn! Bình luận sẽ hiển thị sau khi được duyệt.";
        }
        return Redirect(Function.BlogUrl(blog.Alias, blog.BlogId) + "#binh-luan");
    }
}
