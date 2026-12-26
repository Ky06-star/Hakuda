using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;

public class ProductController : Controller
{
    private readonly HakudaContext _context;
    private readonly AttemptLimiter _limiter;

    public ProductController(HakudaContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    
    [Route("/product/{alias}-{id:int}.html")]
    public async Task<IActionResult> Details(string alias, int id)
    {
        var product = await _context.TbProducts
            .Include(i => i.CategoryProduct)
            .Include(i => i.TbProductImages)
            .FirstOrDefaultAsync(m => m.ProductId == id && m.IsActive);
        if (product == null)
        {
            return NotFound();
        }

        ViewBag.productReview = await _context.TbProductReviews
            .Where(i => i.ProductId == id && i.IsActive)
            .OrderByDescending(i => i.CreatedDate).ToListAsync();

        ViewBag.productRelated = await RelatedProducts.FindAsync(_context, product, 5);

        return View(product);
    }

    [HttpPost("/product/review")]
    public async Task<IActionResult> AddReview(int productId, string name, string email, string phone, string detail, int star = 5)
    {
        var product = await _context.TbProducts.FindAsync(productId);
        if (product == null) return NotFound();

        if (!InputCheck.IsText(name, 50) || !InputCheck.IsText(detail, 200)
            || (!string.IsNullOrEmpty(email) && !InputCheck.IsEmail(email, 50)) || phone?.Length > 50)
        {
            TempData["ReviewMsg"] = "Đánh giá chưa được gửi. Vui lòng nhập họ tên (tối đa 50 ký tự), nội dung (tối đa 200 ký tự) và email hợp lệ nếu có.";
        }
        else if (!_limiter.TryUse("review:" + HttpContext.Connection.RemoteIpAddress, 5, 10))
        {
            TempData["ReviewMsg"] = "Bạn gửi quá nhiều lần. Vui lòng thử lại sau ít phút.";
        }
        else
        {
            _context.TbProductReviews.Add(new TbProductReview
            {
                ProductId = productId,
                Name = name,
                Email = email,
                Phone = phone,
                Detail = detail,
                Star = Math.Clamp(star, 1, 5),
                CreatedDate = DateTime.Now,
                IsActive = false   // chờ quản trị viên duyệt
            });
            await _context.SaveChangesAsync();
            TempData["ReviewMsg"] = "Cảm ơn bạn! Đánh giá sẽ hiển thị sau khi được duyệt.";
        }
        return Redirect(Function.ProductUrl(product.Alias, product.ProductId) + "#danh-gia");
    }
}
