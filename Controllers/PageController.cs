using Microsoft.AspNetCore.Mvc;

namespace Hakuda.Controllers;


public class PageController : Controller
{
    public IActionResult Show(string alias)
    {
        return View(alias);
    }
}
