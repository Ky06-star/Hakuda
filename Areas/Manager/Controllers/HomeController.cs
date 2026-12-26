using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.Areas.Manager.Controllers;

// Quản lý chỉ xử lý đơn hàng nên vào thẳng trang đơn hàng
[Area("Manager")]
[ManagerAuthorize]
public class HomeController : Controller
{
    public IActionResult Index() => RedirectToAction("Index", "Orders");

    public IActionResult Logout()
    {
        HttpContext.Session.SignOutStaff();
        return RedirectToAction("Index", "Login", new { area = "Admin" });
    }
}
