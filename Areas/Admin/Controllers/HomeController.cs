using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;

[Area("Admin")]
[AdminAuthorize]
public class HomeController : Controller
{
    private readonly HakudaContext _context;

    public HomeController(HakudaContext context)
    {
        _context = context;
    }

    // Trang Tổng quan: số liệu cửa hàng, doanh thu, trạng thái đơn, sản phẩm bán chạy, hàng sắp hết
    public async Task<IActionResult> Index(int days = 30)
    {
        const int Completed = 4;   // "Hoàn thành"
        const int Cancelled = 5;   // "Đã hủy"
        const int LowStockLevel = 5;

        if (days != 7 && days != 30 && days != 90) days = 30;
        DateTime from = DateTime.Today.AddDays(1 - days);
        DateTime to = DateTime.Today.AddDays(1);

        var vm = new DashboardViewModel
        {
            Days = days,
            ProductCount = await _context.TbProducts.CountAsync(),
            BlogCount = await _context.TbBlogs.CountAsync(),
            OrderCount = await _context.TbOrders.CountAsync(),
            ContactUnread = await _context.TbContacts.CountAsync(c => c.IsRead == null || c.IsRead == 0),
            LatestOrders = await _context.TbOrders.Include(o => o.OrderStatus)
                .OrderByDescending(o => o.CreatedDate).Take(8).ToListAsync()
        };

        var period = _context.TbOrders.Where(o => o.CreatedDate >= from && o.CreatedDate < to);
        var valid = period.Where(o => o.OrderStatusId != Cancelled);
        var collected = valid.Where(o => o.IsPaid || o.OrderStatusId == Completed);
        // Đơn QR chưa nhận được tiền thì chưa tính là đơn đã đặt
        var placed = valid.Where(o => o.PaymentMethod != "BANK" || o.IsPaid);

        vm.CancelledOrders = await period.CountAsync(o => o.OrderStatusId == Cancelled);
        vm.PeriodOrders = await placed.CountAsync() + vm.CancelledOrders;
        vm.Pending = await valid.Where(o => !o.IsPaid && o.OrderStatusId != Completed)
            .SumAsync(o => (long?)o.TotalAmount) ?? 0;

        var byDay = await collected.GroupBy(o => o.CreatedDate.Value.Date)
            .Select(g => new DailyRevenue { Date = g.Key, Amount = g.Sum(o => (long?)o.TotalAmount) ?? 0, Orders = g.Count() })
            .ToDictionaryAsync(d => d.Date);
        vm.Daily = Enumerable.Range(0, days).Select(i => from.AddDays(i))
            .Select(d => byDay.TryGetValue(d, out var r) ? r : new DailyRevenue { Date = d }).ToList();
        vm.Revenue = vm.Daily.Sum(d => d.Amount);

        int waiting = await valid.CountAsync(o => o.PaymentMethod == "BANK" && !o.IsPaid);
        var byStatus = await period.Where(o => o.OrderStatusId != null && (o.OrderStatusId == Cancelled || o.PaymentMethod != "BANK" || o.IsPaid)).GroupBy(o => o.OrderStatusId.Value)
            .Select(g => new { Id = g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Id, g => g.Count);
        vm.Statuses = (await _context.TbOrderStatuses.OrderBy(s => s.OrderStatusId).ToListAsync())
            .Select(s => new StatusCount { Name = s.Name, Count = byStatus.GetValueOrDefault(s.OrderStatusId) })
            .Prepend(new StatusCount { Name = "Chờ thanh toán", Count = waiting }).ToList();

        vm.TopProducts = await _context.TbOrderDetails
            .Where(d => d.Product != null && placed.Any(o => o.OrderId == d.OrderId))
            .GroupBy(d => new { d.Product.ProductId, d.Product.Title })
            .Select(g => new TopProduct
            {
                ProductId = g.Key.ProductId,
                Title = g.Key.Title,
                Quantity = g.Sum(d => d.Quantity) ?? 0,
                Amount = g.Sum(d => d.Price * d.Quantity) ?? 0
            })
            .OrderByDescending(t => t.Quantity).ThenByDescending(t => t.Amount).Take(5).ToListAsync();

        var stock = _context.TbProducts.Where(p => p.IsActive && !p.IsPreOrder);
        vm.SoldOutCount = await stock.CountAsync(p => (p.Quantity ?? 0) <= 0);
        vm.LowStockCount = await stock.CountAsync(p => p.Quantity > 0 && p.Quantity <= LowStockLevel);
        vm.LowStock = await stock.Where(p => (p.Quantity ?? 0) <= LowStockLevel)
            .OrderBy(p => p.Quantity ?? 0).ThenBy(p => p.Title).Take(5).ToListAsync();

        return View(vm);
    }

   
    public IActionResult Logout()
    {
        HttpContext.Session.SignOutStaff();
        return RedirectToAction("Index", "Login", new { area = "Admin" });
    }
}
