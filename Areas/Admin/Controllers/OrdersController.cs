using Hakuda.Controllers;
using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.Areas.Admin.Controllers;

[Area("Admin")]
[AdminAuthorize]
public class OrdersController : OrderManagementController
{
    public OrdersController(HakudaContext context) : base(context)
    {
    }
}
