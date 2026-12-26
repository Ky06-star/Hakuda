using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;

// Duyệt, ẩn và xóa đánh giá sản phẩm (type = product) và bình luận bài viết (type = blog)
[Area("Admin")]
[AdminAuthorize]
public class ReviewsController : Controller
{
    private const int PageSize = 20;
    private readonly HakudaContext _context;

    public ReviewsController(HakudaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string type = "product", int page = 1)
    {
        bool blog = type == "blog";
        // Mục đang ẩn (chờ duyệt) luôn nằm trên cùng
        var items = blog
            ? _context.TbBlogComments.OrderBy(c => c.IsActive).ThenByDescending(c => c.CreatedDate).Select(c => new FeedbackItem
            {
                Id = c.CommentId, Name = c.Name, Email = c.Email, Detail = c.Detail,
                CreatedDate = c.CreatedDate, IsActive = c.IsActive, TargetTitle = c.Blog.Title,
                TargetUrl = c.Blog == null ? null : Function.BlogUrl(c.Blog.Alias, c.Blog.BlogId)
            })
            : _context.TbProductReviews.OrderBy(r => r.IsActive).ThenByDescending(r => r.CreatedDate).Select(r => new FeedbackItem
            {
                Id = r.ProductReviewId, Name = r.Name, Email = r.Email, Detail = r.Detail, Star = r.Star,
                CreatedDate = r.CreatedDate, IsActive = r.IsActive, TargetTitle = r.Product.Title,
                TargetUrl = r.Product == null ? null : Function.ProductUrl(r.Product.Alias, r.Product.ProductId)
            });

        int total = blog ? await _context.TbBlogComments.CountAsync() : await _context.TbProductReviews.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        return View(new FeedbackViewModel
        {
            Type = blog ? "blog" : "product",
            Items = await items.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            WaitingProduct = await _context.TbProductReviews.CountAsync(r => !r.IsActive),
            WaitingBlog = await _context.TbBlogComments.CountAsync(c => !c.IsActive),
            Page = page,
            TotalPages = pages
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetVisible(string type, int id, bool visible, int page = 1)
    {
        if (type == "blog")
            await _context.TbBlogComments.Where(c => c.CommentId == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.IsActive, visible));
        else
            await _context.TbProductReviews.Where(r => r.ProductReviewId == id).ExecuteUpdateAsync(s => s.SetProperty(r => r.IsActive, visible));
        return RedirectToAction(nameof(Index), new { type, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string type, int id, int page = 1)
    {
        if (type == "blog")
            await _context.TbBlogComments.Where(c => c.CommentId == id).ExecuteDeleteAsync();
        else
            await _context.TbProductReviews.Where(r => r.ProductReviewId == id).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index), new { type, page });
    }
}
