using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Hakuda.Utilities;


public static class Roles
{
    public const int Admin = 1;
    public const int Customer = 2;
    public const int Manager = 3;
}


public class AdminAuthorizeAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var session = context.HttpContext.Session;
        var accountId = session.GetInt32("AccountId");
        var roleId = session.GetInt32("RoleId");

        if (accountId == null || accountId <= 0 || roleId == null)
        {
            context.Result = new RedirectToActionResult("Index", "Login", new { area = "Admin" });
        }
        else if (roleId == Roles.Manager)
        {
            context.Result = new RedirectToActionResult("Index", "Home", new { area = "Manager" });
        }
        else if (roleId != Roles.Admin)
        {
            context.Result = new RedirectToActionResult("Index", "Login", new { area = "Admin" });
        }
        base.OnActionExecuting(context);
    }
}


public class ManagerAuthorizeAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var session = context.HttpContext.Session;
        var accountId = session.GetInt32("AccountId");
        var roleId = session.GetInt32("RoleId");

        if (accountId == null || accountId <= 0 || roleId == null)
        {
            context.Result = new RedirectToActionResult("Index", "Login", new { area = "Admin" });
        }
        else if (roleId == Roles.Admin)
        {
            context.Result = new RedirectToActionResult("Index", "Home", new { area = "Admin" });
        }
        else if (roleId != Roles.Manager)
        {
            context.Result = new RedirectToActionResult("Index", "Login", new { area = "Admin" });
        }
        base.OnActionExecuting(context);
    }
}
