using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;


public class CartController : Controller
{
    private readonly HakudaContext _context;
    private const int ShippingFee = 0; 

    public CartController(HakudaContext context)
    {
        _context = context;
    }

    // Hàng Pre-order không theo tồn kho nhưng mỗi sản phẩm chỉ đặt tối đa chừng này (bằng "max" của ô số lượng trên trang)
    private const int MaxPreOrder = 999;

    // Số lượng còn bán: null = không theo tồn kho (hàng Pre-order)
    private static int? StockOf(TbProduct p)
    {
        return p.IsPreOrder ? (int?)null : Math.Max(p.Quantity ?? 0, 0);
    }

    // Danh sách dòng hàng vượt tồn kho
    private static List<string> StockProblems(CartViewModel vm)
    {
        var list = new List<string>();
        foreach (var l in vm.Lines)
        {
            if (l.Stock == null)
            {
                if (l.Quantity > MaxPreOrder) list.Add($"\"{l.Product.Title}\": chỉ đặt trước tối đa {MaxPreOrder} sản phẩm, bạn đang đặt {l.Quantity}.");
                continue;
            }
            if (l.Stock.Value <= 0) list.Add($"\"{l.Product.Title}\" đã hết hàng.");
            else if (l.Quantity > l.Stock.Value) list.Add($"\"{l.Product.Title}\": kho chỉ còn {l.Stock.Value} sản phẩm, bạn đang đặt {l.Quantity}.");
        }
        return list;
    }

    private async Task<CartViewModel> BuildCartAsync()
    {
        var cart = HttpContext.Session.GetCart();
        var ids = cart.Select(c => c.ProductId).ToList();
        var products = await _context.TbProducts.Where(p => ids.Contains(p.ProductId)).ToListAsync();
        var vm = new CartViewModel();
        foreach (var item in cart)
        {
            var p = products.FirstOrDefault(x => x.ProductId == item.ProductId);
            if (p == null) continue;
            vm.Lines.Add(new CartLine
            {
                Product = p,
                Quantity = item.Quantity,
                UnitPrice = Function.EffectivePrice(p.Price, p.PriceSale),
                Stock = StockOf(p)
            });
        }
        return vm;
    }

    [HttpGet("/gio-hang")]
    public async Task<IActionResult> Index()
    {
        return View(await BuildCartAsync());
    }

    [HttpPost("/gio-hang/them")]
    public async Task<IActionResult> Add(int id, int quantity = 1)
    {
        if (quantity < 1) quantity = 1;
        var p = await _context.TbProducts.FindAsync(id);
        if (p == null || !p.IsActive) return NotFound();

        var stock = StockOf(p);
        var cart = HttpContext.Session.GetCart();
        var line = cart.FirstOrDefault(c => c.ProductId == id);
        int current = line?.Quantity ?? 0;
        string msg = null;
        bool ok = true;

        if (stock != null && stock.Value <= 0)
        {
            ok = false;
            msg = $"Sản phẩm \"{p.Title}\" hiện đã hết hàng.";
        }
        else
        {
            int limit = stock ?? MaxPreOrder;
            int want = (int)Math.Min((long)current + quantity, int.MaxValue);   // cộng bằng long để không tràn thành số âm
            if (stock == null && want > limit)
            {
                msg = $"Sản phẩm \"{p.Title}\" chỉ đặt trước tối đa {limit} sản phẩm, đã điều chỉnh số lượng trong giỏ về {limit}.";
                want = limit;
            }
            else if (stock != null && want > stock.Value)
            {
                msg = current >= stock.Value
                    ? $"Trong giỏ đã có {stock.Value} sản phẩm \"{p.Title}\", bằng số lượng còn trong kho."
                    : $"Kho chỉ còn {stock.Value} sản phẩm \"{p.Title}\", đã điều chỉnh số lượng trong giỏ về {stock.Value}.";
                want = stock.Value;
            }
            if (line == null) cart.Add(new CartItem { ProductId = id, Quantity = want });
            else line.Quantity = want;
            HttpContext.Session.SaveCart(cart);
        }

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return Json(new { status = ok, count = cart.Sum(c => c.Quantity), message = msg });
        }
        if (msg != null) TempData["CartMsg"] = msg;
        return Redirect("/gio-hang");
    }

    [HttpPost("/gio-hang/cap-nhat")]
    public async Task<IActionResult> Update(int id, int quantity)
    {
        var cart = HttpContext.Session.GetCart();
        var line = cart.FirstOrDefault(c => c.ProductId == id);
        if (line != null)
        {
            if (quantity <= 0)
            {
                cart.Remove(line);
            }
            else
            {
                var p = await _context.TbProducts.FindAsync(id);
                var stock = p == null ? 0 : StockOf(p);
                if (stock != null && quantity > stock.Value)
                {
                    TempData["CartMsg"] = $"Kho chỉ còn {stock.Value} sản phẩm \"{p?.Title}\", đã điều chỉnh số lượng.";
                    quantity = stock.Value;
                }
                else if (stock == null && quantity > MaxPreOrder)
                {
                    TempData["CartMsg"] = $"Sản phẩm \"{p?.Title}\" chỉ đặt trước tối đa {MaxPreOrder} sản phẩm, đã điều chỉnh số lượng.";
                    quantity = MaxPreOrder;
                }
                if (quantity <= 0) cart.Remove(line);
                else line.Quantity = quantity;
            }
        }
        HttpContext.Session.SaveCart(cart);
        return Redirect("/gio-hang");
    }

    [HttpGet("/gio-hang/xoa/{id:int}")]
    public IActionResult Remove(int id)
    {
        var cart = HttpContext.Session.GetCart();
        cart.RemoveAll(c => c.ProductId == id);
        HttpContext.Session.SaveCart(cart);
        return Redirect("/gio-hang");
    }

    [HttpGet("/gio-hang/thanh-toan")]
    public async Task<IActionResult> Checkout()
    {
        var vm = await BuildCartAsync();
        if (vm.Lines.Count == 0) return Redirect("/gio-hang");
        var problems = StockProblems(vm);
        if (problems.Count > 0)
        {
            TempData["CartMsg"] = "Vui lòng điều chỉnh giỏ hàng trước khi thanh toán:\n" + string.Join("\n", problems);
            return Redirect("/gio-hang");
        }
        ViewBag.ShippingFee = ShippingFee;
        // Khách đã đăng nhập: điền sẵn họ tên, số điện thoại, email
        if (HttpContext.Session.GetInt32("CustomerId") is int customerId)
        {
            ViewBag.Customer = await _context.TbAccounts.FindAsync(customerId);
        }
        return View(vm);
    }

    [HttpPost("/gio-hang/thanh-toan")]
    public async Task<IActionResult> Checkout(string customerName, string phone, string email,
        string address, string note, string paymentMethod)
    {
        var vm = await BuildCartAsync();
        if (vm.Lines.Count == 0) return Redirect("/gio-hang");
        ViewBag.ShippingFee = ShippingFee;

        customerName = customerName?.Trim();
        phone = phone?.Trim();
        email = email?.Trim();
        address = address?.Trim();
        note = note?.Trim();
        ViewBag.Error =
            string.IsNullOrEmpty(customerName) || string.IsNullOrEmpty(phone) || string.IsNullOrEmpty(address) ? "Vui lòng nhập đầy đủ họ tên, số điện thoại và địa chỉ."
            : !InputCheck.IsPhone(phone) ? "Số điện thoại không hợp lệ."
            : !string.IsNullOrEmpty(email) && !InputCheck.IsEmail(email, 150) ? "Email không hợp lệ."
            : customerName.Length > 150 || address.Length > 250 || note?.Length > 500 ? "Họ tên, địa chỉ hoặc ghi chú quá dài."
            : null;
        if (ViewBag.Error != null) return View(vm);

        bool prepaid = paymentMethod == "BANK";
        if (vm.HasPreOrder && !prepaid)
        {
            ViewBag.Error = "Hàng Pre-Order chỉ nhận thanh toán trước, không áp dụng thanh toán khi nhận hàng.";
            return View(vm);
        }

        var problems = StockProblems(vm);
        if (problems.Count > 0)
        {
            TempData["CartMsg"] = "Rất tiếc, một số sản phẩm không đủ hàng:\n" + string.Join("\n", problems);
            return Redirect("/gio-hang");
        }

        // Cột TotalAmount kiểu int: đơn vượt giới hạn thì báo khách, không để tổng tiền bị tràn thành số âm
        if (vm.Total + ShippingFee > int.MaxValue)
        {
            ViewBag.Error = "Giá trị đơn hàng quá lớn để đặt trực tuyến. Vui lòng giảm số lượng hoặc liên hệ với shop.";
            return View(vm);
        }

        var order = new TbOrder
        {
            // Mã ngẫu nhiên (bỏ các ký tự dễ nhầm như 0/O, 1/I) để người lạ không đoán được đơn của khách khác
            Code = "HK" + System.Security.Cryptography.RandomNumberGenerator.GetString("23456789ABCDEFGHJKLMNPQRSTUVWXYZ", 10),
            CustomerName = customerName,
            Phone = phone,
            Email = email,
            Address = address,
            Note = note,
            ShippingFee = ShippingFee,
            TotalAmount = (int)(vm.Total + ShippingFee),
            Quanlity = vm.Count,
            PaymentMethod = prepaid ? "BANK" : "COD",
            IsPaid = false,
            OrderStatusId = 1,
            CreatedDate = DateTime.Now,
            CreatedBy = HttpContext.Session.GetString("CustomerUsername")   // null nếu khách không đăng nhập
        };
        foreach (var line in vm.Lines)
        {
            order.TbOrderDetails.Add(new TbOrderDetail
            {
                ProductId = line.Product.ProductId,
                Price = line.UnitPrice,
                Quantity = line.Quantity
            });
        }
        // Lưu đơn và trừ kho trong cùng một giao dịch; trừ kho có điều kiện "còn đủ hàng" nên không bán lố khi nhiều người đặt cùng lúc
        await using var tx = await _context.Database.BeginTransactionAsync();
        _context.TbOrders.Add(order);
        await _context.SaveChangesAsync();

        foreach (var line in vm.Lines.Where(l => l.Stock != null))
        {
            int pid = line.Product.ProductId;
            int qty = line.Quantity;
            int affected = await _context.TbProducts
                .Where(p => p.ProductId == pid && p.Quantity >= qty)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(p => p.Quantity, p => p.Quantity - qty)
                    .SetProperty(p => p.UnitInStock, p => p.Quantity - qty));
            if (affected == 0)
            {
                await tx.RollbackAsync();
                TempData["CartMsg"] = $"Rất tiếc, \"{line.Product.Title}\" vừa có người khác đặt nên không còn đủ hàng. Vui lòng kiểm tra lại giỏ hàng.";
                return Redirect("/gio-hang");
            }
        }
        await tx.CommitAsync();

        HttpContext.Session.SaveCart(new List<CartItem>());
        HttpContext.Session.AddMyOrder(order.Code);
        if (prepaid)
        {
            // Thanh toán trước: sang trang quét mã QR, đơn chỉ thành công khi shop nhận được tiền
            return Redirect("/don-hang/" + order.Code);
        }
        return Redirect("/don-hang/" + order.Code + "?new=1");
    }

    // theme gọi /cart.js để lấy số lượng giỏ hàng
    [HttpGet("/cart.js")]
    public IActionResult CartJs()
    {
        var cart = HttpContext.Session.GetCart();
        return Json(new { item_count = cart.Sum(c => c.Quantity), total_price = 0, items = new object[0] });
    }
}