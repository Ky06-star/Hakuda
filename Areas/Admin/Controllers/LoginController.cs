using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.Areas.Admin.Controllers;


[Area("Admin")]
public class LoginController : Controller
{
    private readonly LoginService _login;

    public LoginController(LoginService login)
    {
        _login = login;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Index(string username, string password)
    {
        var (acc, error) = await _login.LoginAsync(username, password, HttpContext.Connection.RemoteIpAddress?.ToString(), staffOnly: true);
        if (acc == null)
        {
            ViewBag.Message = error;
            return View();
        }
        HttpContext.Session.SignInStaff(acc);
        return Redirect(acc.RoleId == Roles.Admin ? "/Admin" : "/Manager");
    }
}
