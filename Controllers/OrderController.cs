using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;


public class OrderController : Controller
{
    private readonly HakudaContext _context;
    private readonly AttemptLimiter _limiter;

    public OrderController(HakudaContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    [HttpGet("/don-hang/{code}")]
    public async Task<IActionResult> Details(string code)
    {
        var order = await _context.TbOrders
            .Include(o => o.OrderStatus)
            .Include(o => o.TbOrderDetails).ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(o => o.Code == code);
        // Mã sai và đơn của người khác đều hiện cùng một trang, để không lộ mã đơn nào có thật
        if (order == null || !HttpContext.Session.CanViewOrder(order)) return View("Verify", code);
        ViewBag.CanCancel = order.AwaitingPayment && HttpContext.Session.OwnsOrder(order);
        return View(order);
    }

    // Tra cứu đơn bằng mã đơn và số điện thoại đã đặt hàng (không cần tài khoản)
    [HttpGet("/tra-cuu-don")]
    public IActionResult Lookup()
    {
        return View("Verify");
    }

    [HttpPost("/tra-cuu-don")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lookup(string code, string phone)
    {
        code = code?.Trim();
        if (!_limiter.TryUse("order:" + HttpContext.Connection.RemoteIpAddress, 10, 5))
        {
            ViewBag.Error = "Bạn đã thử quá nhiều lần. Vui lòng thử lại sau 5 phút.";
            return View("Verify", code);
        }
        var order = await _context.TbOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Code == code);
        string typed = InputCheck.NormalizePhone(phone);
        if (order == null || typed.Length == 0 || typed != InputCheck.NormalizePhone(order.Phone))
        {
            ViewBag.Error = "Mã đơn hoặc số điện thoại không đúng.";
            return View("Verify", code);
        }
        HttpContext.Session.AddVerifiedOrder(order.Code);
        return Redirect("/don-hang/" + order.Code);
    }

    // Trang quét mã QR hỏi định kỳ xem shop đã nhận được tiền chưa
    [HttpGet("/don-hang/{code}/trang-thai")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> PaymentState(string code)
    {
        var order = await _context.TbOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Code == code);
        if (order == null || !HttpContext.Session.CanViewOrder(order)) return NotFound();
        return Json(new { waiting = order.AwaitingPayment, paid = order.IsPaid && order.OrderStatusId != 5 });
    }

    // Khách tự huỷ đơn QR chưa thanh toán: hoàn tồn kho và đưa hàng trở lại giỏ
    [HttpPost("/don-hang/{code}/huy")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string code)
    {
        var order = await _context.TbOrders.AsNoTracking().Include(o => o.TbOrderDetails).FirstOrDefaultAsync(o => o.Code == code);
        if (order == null || !HttpContext.Session.OwnsOrder(order)) return NotFound();

        // Chỉ huỷ khi đơn vẫn chưa thanh toán, kể cả lúc shop đang xác nhận tiền cùng thời điểm
        await using var tx = await _context.Database.BeginTransactionAsync();
        int affected = await _context.TbOrders
            .Where(o => o.OrderId == order.OrderId && o.PaymentMethod == "BANK" && !o.IsPaid && o.OrderStatusId != 5)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.OrderStatusId, 5)
                .SetProperty(o => o.ModifiedDate, DateTime.Now)
                .SetProperty(o => o.ModifiedBy, "Khách hàng"));
        if (affected == 0) return Redirect("/don-hang/" + code);
        await StockHelper.RestoreAsync(_context, order.OrderId);
        await tx.CommitAsync();

        var cart = HttpContext.Session.GetCart();
        foreach (var d in order.TbOrderDetails.Where(d => d.ProductId != null && d.Quantity > 0))
        {
            var line = cart.FirstOrDefault(c => c.ProductId == d.ProductId);
            if (line == null) cart.Add(new CartItem { ProductId = d.ProductId.Value, Quantity = d.Quantity.Value });
            else line.Quantity += d.Quantity.Value;
        }
        HttpContext.Session.SaveCart(cart);
        TempData["CartMsg"] = $"Đã hủy đơn {code}. Sản phẩm đã được đưa lại vào giỏ hàng.";
        return Redirect("/gio-hang");
    }
}