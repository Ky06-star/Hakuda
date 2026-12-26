using Hakuda.Models;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Utilities;

// Đăng xuất ngay khi tài khoản bị khóa, bị đổi vai trò hoặc đã đổi mật khẩu ở nơi khác.
// Nếu không có bước này, người bị khóa vẫn dùng tiếp được cho tới khi hết phiên.
public class SessionGuard
{
    private readonly RequestDelegate _next;

    public SessionGuard(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext http, HakudaContext db)
    {
        var session = http.Session;
        if (session.GetInt32("AccountId") is int staffId)
        {
            var acc = await FindAsync(db, staffId);
            if (acc == null || acc.RoleId != session.GetInt32("RoleId") || PasswordHelper.Stamp(acc.Password) != session.GetString("StaffStamp"))
                session.SignOutStaff();
        }
        if (session.GetInt32("CustomerId") is int customerId)
        {
            var acc = await FindAsync(db, customerId);
            if (acc == null || acc.RoleId is Roles.Admin or Roles.Manager || PasswordHelper.Stamp(acc.Password) != session.GetString("CustomerStamp"))
                session.SignOutCustomer();
        }
        await _next(http);
    }

    private static Task<TbAccount> FindAsync(HakudaContext db, int id) =>
        db.TbAccounts.AsNoTracking().FirstOrDefaultAsync(m => m.AccountId == id && m.IsActive);
}
