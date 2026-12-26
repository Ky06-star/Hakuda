using Hakuda.Controllers;
using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.Areas.Manager.Controllers;

[Area("Manager")]
[ManagerAuthorize]
public class OrdersController : OrderManagementController
{
    public OrdersController(HakudaContext context) : base(context)
    {
    }
}
