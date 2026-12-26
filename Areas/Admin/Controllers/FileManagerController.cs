using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.Areas.Admin.Controllers;


public class FileManagerController : Controller
{
    [Area("Admin")]
    [AdminAuthorize]
    [Route("/Admin/file-manager")]
    public IActionResult Index()
    {
        return View();
    }
}
