using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;

// Trang cá nhân của khách: thông tin, đổi mật khẩu và các đơn đã đặt
public class ProfileController : Controller
{
    private const int PageSize = 10;

    private readonly HakudaContext _context;
    private readonly AttemptLimiter _limiter;

    public ProfileController(HakudaContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    [HttpGet("/tai-khoan")]
    public async Task<IActionResult> Index()
    {
        var acc = await CurrentAsync();
        return acc == null ? ToLogin("/tai-khoan") : View(acc);
    }

    [HttpPost("/tai-khoan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(string fullName, string email, string phone)
    {
        var acc = await CurrentAsync();
        if (acc == null) return ToLogin("/tai-khoan");

        fullName = fullName?.Trim();
        email = email?.Trim();
        phone = phone?.Trim();
        ViewBag.InfoError =
            !InputCheck.IsText(fullName, 50) ? "Vui lòng nhập họ tên (tối đa 50 ký tự)."
            : !InputCheck.IsEmail(email, 50) ? "Email không hợp lệ."
            : !string.IsNullOrEmpty(phone) && !InputCheck.IsPhone(phone) ? "Số điện thoại không hợp lệ."
            : await _context.TbAccounts.AnyAsync(m => m.Email == email && m.AccountId != acc.AccountId) ? "Email này đã được tài khoản khác sử dụng."
            : null;

        acc.FullName = fullName;
        acc.Email = email;
        acc.Phone = phone;
        if (ViewBag.InfoError != null) return View("Index", acc);   // chưa lưu, chỉ giữ lại những gì khách vừa nhập

        await _context.SaveChangesAsync();
        HttpContext.Session.SignInCustomer(acc);
        TempData["ProfileMsg"] = "Đã lưu thông tin của bạn.";
        return Redirect("/tai-khoan");
    }

    [HttpPost("/tai-khoan/mat-khau")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        var acc = await CurrentAsync();
        if (acc == null) return ToLogin("/tai-khoan");

        string key = "password:" + acc.AccountId;
        ViewBag.PasswordError =
            (newPassword ?? "").Length < PasswordHelper.MinLength ? $"Mật khẩu mới cần ít nhất {PasswordHelper.MinLength} ký tự."
            : newPassword != confirmPassword ? "Mật khẩu nhập lại không khớp."
            : !_limiter.TryUse(key, 5, 5) ? "Bạn đã nhập sai quá nhiều lần. Vui lòng thử lại sau 5 phút."
            : !PasswordHelper.Verify(currentPassword, acc.Password) ? "Mật khẩu hiện tại không đúng."
            : null;
        if (ViewBag.PasswordError != null) return View("Index", acc);

        _limiter.Reset(key);
        acc.Password = PasswordHelper.Hash(newPassword);
        await _context.SaveChangesAsync();
        HttpContext.Session.SignInCustomer(acc);   // giữ đăng nhập ở máy này; các máy khác phải đăng nhập lại
        TempData["ProfileMsg"] = "Đã đổi mật khẩu.";
        return Redirect("/tai-khoan");
    }

    [HttpGet("/tai-khoan/don-hang")]
    public async Task<IActionResult> Orders(int page = 1)
    {
        var acc = await CurrentAsync();
        if (acc == null) return ToLogin("/tai-khoan/don-hang");

        var mine = _context.TbOrders.AsNoTracking().Where(o => o.CreatedBy == acc.Username);
        int pages = Math.Max(1, (int)Math.Ceiling(await mine.CountAsync() / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        ViewBag.Page = page;
        ViewBag.TotalPages = pages;
        return View(await mine
            .Include(o => o.OrderStatus)
            .Include(o => o.TbOrderDetails).ThenInclude(d => d.Product)
            .OrderByDescending(o => o.OrderId)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync());
    }

    // Tài khoản khách đang đăng nhập; null nếu chưa đăng nhập hoặc tài khoản đã bị khóa
    private async Task<TbAccount> CurrentAsync()
    {
        if (HttpContext.Session.GetInt32("CustomerId") is not int id) return null;
        var acc = await _context.TbAccounts.FirstOrDefaultAsync(m => m.AccountId == id && m.IsActive);
        if (acc == null) HttpContext.Session.SignOutCustomer();
        return acc;
    }

    private RedirectResult ToLogin(string returnUrl) => Redirect("/dang-nhap?returnUrl=" + returnUrl);
}
