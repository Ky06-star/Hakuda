using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.ViewComponents;


public class CartCountViewComponent : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var count = HttpContext.Session.GetCart().Sum(c => c.Quantity);
        return Content(count.ToString());
    }
}
