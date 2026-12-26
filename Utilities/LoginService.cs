using Hakuda.Models;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Utilities;

// Kiểm tra đăng nhập, dùng chung cho /dang-nhap và /Admin/Login
public class LoginService
{
    private const int MaxAttempts = 5, LockMinutes = 5;

    private readonly HakudaContext _context;
    private readonly AttemptLimiter _limiter;

    public LoginService(HakudaContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    // staffOnly: chỉ nhận tài khoản Admin và Quản lý. Đăng nhập sai thì Account = null và Error có nội dung.
    public async Task<(TbAccount Account, string Error)> LoginAsync(string username, string password, string ip, bool staffOnly = false)
    {
        username = username?.Trim();
        var acc = string.IsNullOrEmpty(username) ? null
            : await _context.TbAccounts.FirstOrDefaultAsync(m => m.Username == username && m.IsActive);

        string key = $"login:{acc?.AccountId}:{ip}";
        if (!_limiter.TryUse(key, MaxAttempts, LockMinutes))
        {
            return (null, $"Bạn đã nhập sai quá {MaxAttempts} lần. Vui lòng thử lại sau {LockMinutes} phút.");
        }

        bool ok = PasswordHelper.Verify(password, acc?.Password);
        if (!ok || acc == null || (staffOnly && acc.RoleId != Roles.Admin && acc.RoleId != Roles.Manager))
        {
            return (null, "Sai tên đăng nhập hoặc mật khẩu");
        }

        _limiter.Reset(key);
        if (PasswordHelper.IsLegacy(acc.Password)) acc.Password = PasswordHelper.Hash(password);
        acc.LastLogin = DateTime.Now;
        await _context.SaveChangesAsync();
        return (acc, null);
    }
}
