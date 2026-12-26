using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;

// Quản lý tài khoản: tạo mới, sửa thông tin, phân quyền, khóa và đặt lại mật khẩu.
// Không có chức năng xóa vì đơn hàng ghi tên đăng nhập của người đặt và người xử lý; muốn ngừng sử dụng thì khóa.
[Area("Admin")]
[AdminAuthorize]
public class AccountsController : Controller
{
    private const int PageSize = 20;

    private readonly HakudaContext _context;
    private readonly AttemptLimiter _limiter;

    public AccountsController(HakudaContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    // Admin không tự khóa hay tự hạ quyền mình, nên luôn còn ít nhất một Admin vào được trang quản trị
    private bool IsSelf(int id) => id == HttpContext.Session.GetInt32("AccountId");

    public async Task<IActionResult> Index(string q, int? role, bool? active, int page = 1)
    {
        var accounts = _context.TbAccounts.AsNoTracking().Include(m => m.Role).AsQueryable();
        q = q?.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            accounts = accounts.Where(m => m.Username.Contains(q) || m.FullName.Contains(q) || m.Email.Contains(q) || m.Phone.Contains(q));
        }
        if (role != null) accounts = accounts.Where(m => m.RoleId == role);
        if (active != null) accounts = accounts.Where(m => m.IsActive == active);

        int total = await accounts.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        var items = await accounts.OrderByDescending(m => m.AccountId).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        var names = items.Select(m => m.Username).ToList();
        var counts = await _context.TbOrders.Where(o => names.Contains(o.CreatedBy))
            .GroupBy(o => o.CreatedBy).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        return View(new AccountListViewModel
        {
            Items = items,
            Roles = await _context.TbRoles.AsNoTracking().ToListAsync(),
            OrderCounts = counts.ToDictionary(c => c.Key, c => c.Count, StringComparer.OrdinalIgnoreCase),
            Q = q, Role = role, Active = active,
            Total = total, Page = page, TotalPages = pages
        });
    }

    public async Task<IActionResult> Create()
    {
        return await FormAsync(new TbAccount { RoleId = Roles.Customer, IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string username, string fullName, string email, string phone, int roleId, string password, string confirmPassword)
    {
        var acc = new TbAccount { Username = username?.Trim(), IsActive = true };
        Fill(acc, fullName, email, phone);
        acc.RoleId = roleId;
        ViewBag.Error =
            !InputCheck.IsUsername(acc.Username) ? InputCheck.UsernameRule
            : await _context.TbAccounts.AnyAsync(m => m.Username == acc.Username) ? "Tên đăng nhập này đã có người dùng."
            : await CheckInfoAsync(acc)
            ?? CheckPassword(password, confirmPassword);
        if (ViewBag.Error != null) return await FormAsync(acc);

        acc.Password = PasswordHelper.Hash(password);
        _context.TbAccounts.Add(acc);
        await _context.SaveChangesAsync();
        TempData["AccMsg"] = $"Đã tạo tài khoản \"{acc.Username}\".";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var acc = await _context.TbAccounts.FindAsync(id);
        return acc == null ? NotFound() : await FormAsync(acc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string fullName, string email, string phone, int? roleId)
    {
        var acc = await _context.TbAccounts.FindAsync(id);
        if (acc == null) return NotFound();
        Fill(acc, fullName, email, phone);
        if (!IsSelf(id)) acc.RoleId = roleId;
        ViewBag.Error = await CheckInfoAsync(acc);
        if (ViewBag.Error != null) return await FormAsync(acc);   // chưa lưu, chỉ giữ lại những gì vừa nhập

        await _context.SaveChangesAsync();
        if (IsSelf(id)) HttpContext.Session.SignInStaff(acc);
        TempData["AccMsg"] = $"Đã lưu tài khoản \"{acc.Username}\".";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, string currentPassword, string password, string confirmPassword)
    {
        var acc = await _context.TbAccounts.FindAsync(id);
        if (acc == null) return NotFound();
        // Đổi mật khẩu của chính mình thì phải nhập đúng mật khẩu đang dùng
        string key = "password:" + id;
        ViewBag.PasswordError = CheckPassword(password, confirmPassword)
            ?? (!IsSelf(id) ? null
                : !_limiter.TryUse(key, 5, 5) ? "Bạn đã nhập sai quá nhiều lần. Vui lòng thử lại sau 5 phút."
                : !PasswordHelper.Verify(currentPassword, acc.Password) ? "Mật khẩu hiện tại không đúng."
                : null);
        if (ViewBag.PasswordError != null) return await FormAsync(acc);

        acc.Password = PasswordHelper.Hash(password);
        await _context.SaveChangesAsync();
        if (IsSelf(id))
        {
            _limiter.Reset(key);
            HttpContext.Session.SignInStaff(acc);
        }
        TempData["AccMsg"] = $"Đã đổi mật khẩu của \"{acc.Username}\". Các máy đang đăng nhập tài khoản này phải đăng nhập lại.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetActive(int id, bool active, string returnUrl)
    {
        var acc = await _context.TbAccounts.FindAsync(id);
        if (acc == null) return NotFound();
        if (IsSelf(id))
        {
            TempData["AccMsg"] = "Bạn không thể khóa tài khoản đang đăng nhập.";
        }
        else
        {
            acc.IsActive = active;
            await _context.SaveChangesAsync();
            TempData["AccMsg"] = active ? $"Đã mở khóa tài khoản \"{acc.Username}\"." : $"Đã khóa tài khoản \"{acc.Username}\".";
        }
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    private static void Fill(TbAccount acc, string fullName, string email, string phone)
    {
        acc.FullName = fullName?.Trim();
        acc.Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        acc.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
    }

    private async Task<string> CheckInfoAsync(TbAccount acc)
    {
        return !InputCheck.IsText(acc.FullName, 50) ? "Vui lòng nhập họ tên (tối đa 50 ký tự)."
            : acc.Email != null && !InputCheck.IsEmail(acc.Email, 50) ? "Email không hợp lệ."
            : acc.Phone != null && !InputCheck.IsPhone(acc.Phone) ? "Số điện thoại không hợp lệ."
            : acc.RoleId is not (Roles.Admin or Roles.Customer or Roles.Manager) ? "Vui lòng chọn vai trò."
            : acc.Email != null && await _context.TbAccounts.AnyAsync(m => m.Email == acc.Email && m.AccountId != acc.AccountId) ? "Email này đã được tài khoản khác sử dụng."
            : null;
    }

    private static string CheckPassword(string password, string confirmPassword)
    {
        return (password ?? "").Length < PasswordHelper.MinLength ? $"Mật khẩu cần ít nhất {PasswordHelper.MinLength} ký tự."
            : password != confirmPassword ? "Mật khẩu nhập lại không khớp."
            : null;
    }

    private async Task<IActionResult> FormAsync(TbAccount acc)
    {
        ViewBag.Roles = await _context.TbRoles.AsNoTracking().ToListAsync();
        ViewBag.IsSelf = acc.AccountId > 0 && IsSelf(acc.AccountId);
        return View("Form", acc);
    }
}
