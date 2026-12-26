using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;


public class AccountController : Controller
{
    private readonly HakudaContext _context;
    private readonly LoginService _login;

    public AccountController(HakudaContext context, LoginService login)
    {
        _context = context;
        _login = login;
    }

    [HttpGet("/dang-nhap")]
    public IActionResult Login(string returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost("/dang-nhap")]
    public async Task<IActionResult> Login(string username, string password, string returnUrl)
    {
        var (acc, error) = await _login.LoginAsync(username, password, HttpContext.Connection.RemoteIpAddress?.ToString());
        if (acc == null)
        {
            ViewBag.Error = error;
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        // Admin / Quản lý: đăng nhập luôn vào khu quản trị tương ứng
        if (acc.RoleId == Roles.Admin || acc.RoleId == Roles.Manager)
        {
            HttpContext.Session.SignInStaff(acc);
            return Redirect(acc.RoleId == Roles.Admin ? "/Admin" : "/Manager");
        }

        HttpContext.Session.SignInCustomer(acc);

        // Đơn vừa đặt trong phiên này trước khi đăng nhập thì đưa vào tài khoản
        var guestOrders = HttpContext.Session.GetMyOrders();
        if (guestOrders.Count > 0)
        {
            await _context.TbOrders.Where(o => guestOrders.Contains(o.Code) && o.CreatedBy == null)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.CreatedBy, acc.Username));
        }
        // Chỉ chuyển tới địa chỉ trong website, không theo đường dẫn lạ
        return Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }

    [HttpGet("/dang-ky")]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost("/dang-ky")]
    public async Task<IActionResult> Register(string fullName, string email, string phone, string username, string password, string confirmPassword)
    {
        fullName = fullName?.Trim();
        email = email?.Trim();
        phone = phone?.Trim();
        username = username?.Trim();

        ViewBag.Error =
            !InputCheck.IsText(fullName, 50) ? "Vui lòng nhập họ tên (tối đa 50 ký tự)."
            : !InputCheck.IsEmail(email, 50) ? "Email không hợp lệ."
            : !string.IsNullOrEmpty(phone) && !InputCheck.IsPhone(phone) ? "Số điện thoại không hợp lệ."
            : !InputCheck.IsUsername(username) ? InputCheck.UsernameRule
            : (password ?? "").Length < PasswordHelper.MinLength ? $"Mật khẩu cần ít nhất {PasswordHelper.MinLength} ký tự."
            : password != confirmPassword ? "Mật khẩu nhập lại không khớp."
            : await _context.TbAccounts.AnyAsync(m => m.Username == username) ? "Tên đăng nhập này đã có người dùng."
            : await _context.TbAccounts.AnyAsync(m => m.Email == email) ? "Email này đã được đăng ký."
            : null;
        if (ViewBag.Error != null) return View();

        _context.TbAccounts.Add(new TbAccount
        {
            Username = username,
            Password = PasswordHelper.Hash(password),
            FullName = fullName,
            Email = email,
            Phone = phone,
            RoleId = Roles.Customer,
            IsActive = true
        });
        await _context.SaveChangesAsync();
        return Redirect("/dang-nhap");
    }

    [HttpGet("/dang-xuat")]
    public IActionResult Logout()
    {
        HttpContext.Session.SignOutCustomer();
        return Redirect("/");
    }
}
