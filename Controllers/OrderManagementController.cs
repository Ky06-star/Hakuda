using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Controllers;

// Xử lý đơn hàng, dùng chung cho khu vực Admin và khu vực Quản lý
public abstract class OrderManagementController : Controller
{
    private const int PageSize = 20;

    private readonly HakudaContext _context;

    protected OrderManagementController(HakudaContext context)
    {
        _context = context;
    }

    // status: lọc theo trạng thái; 0 = đơn QR đang chờ thanh toán
    // q: mã đơn, tên, số điện thoại hoặc email; from/to: ngày đặt; account: đơn của một tài khoản
    public async Task<IActionResult> Index(int? status, string q, DateTime? from, DateTime? to, string account, int page = 1)
    {
        var orders = _context.TbOrders.AsNoTracking().Include(o => o.OrderStatus).AsQueryable();
        q = q?.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            // Số điện thoại có thể được viết 0900 000 000, 0900.000.000 hay +84900000000: so phần sau số 0 đầu
            string phone = InputCheck.IsPhone(q) ? InputCheck.NormalizePhone(q).TrimStart('0') : q;
            orders = orders.Where(o => o.Code.Contains(q) || o.CustomerName.Contains(q) || o.Email.Contains(q)
                || o.Phone.Replace(" ", "").Replace(".", "").Replace("-", "").Contains(phone));
        }
        if (from != null) orders = orders.Where(o => o.CreatedDate >= from);
        if (to != null) orders = orders.Where(o => o.CreatedDate.Value.Date <= to);
        if (!string.IsNullOrEmpty(account)) orders = orders.Where(o => o.CreatedBy == account);
        if (status == 0) orders = orders.Where(o => o.PaymentMethod == "BANK" && !o.IsPaid && o.OrderStatusId != 5);
        else if (status != null) orders = orders.Where(o => o.OrderStatusId == status && (status == 5 || o.PaymentMethod != "BANK" || o.IsPaid));

        int total = await orders.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);
        return View(new OrderListViewModel
        {
            Items = await orders.OrderByDescending(o => o.CreatedDate).ThenByDescending(o => o.OrderId)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Statuses = await _context.TbOrderStatuses.OrderBy(s => s.OrderStatusId).ToListAsync(),
            Status = status, Q = q, From = from, To = to, Account = account,
            Total = total, Page = page, TotalPages = pages
        });
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var order = await _context.TbOrders
            .Include(o => o.OrderStatus)
            .Include(o => o.TbOrderDetails).ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(o => o.OrderId == id);
        if (order == null) return NotFound();
        ViewBag.Statuses = await _context.TbOrderStatuses.ToListAsync();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, int orderStatusId)
    {
        var order = await _context.TbOrders.FindAsync(id);
        if (order == null || !await _context.TbOrderStatuses.AnyAsync(s => s.OrderStatusId == orderStatusId)) return NotFound();

        // Trạng thái 5 = "Đã hủy": huỷ đơn thì hoàn lại tồn kho; khôi phục đơn thì trừ kho lại (nếu còn đủ hàng)
        const int Cancelled = 5;
        bool wasCancelled = order.OrderStatusId == Cancelled;
        bool willCancel = orderStatusId == Cancelled;

        // Đơn thanh toán trước chưa nhận được tiền thì chưa được xử lý, giao hàng hay hoàn thành
        if (order.PaymentMethod == "BANK" && !order.IsPaid && orderStatusId != 1 && !willCancel)
        {
            TempData["OrderMsg"] = "Đơn thanh toán trước chưa nhận được tiền. Hãy xác nhận đã nhận tiền trước khi đổi trạng thái.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        if (!wasCancelled && willCancel)
        {
            await StockHelper.RestoreAsync(_context, id);
        }
        else if (wasCancelled && !willCancel)
        {
            if (!await StockHelper.DeductAsync(_context, id))
            {
                await tx.RollbackAsync();
                TempData["OrderMsg"] = "Không đủ hàng trong kho để khôi phục đơn này.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }
        order.OrderStatusId = orderStatusId;
        order.ModifiedDate = DateTime.Now;
        order.ModifiedBy = HttpContext.Session.GetString("Username");
        await _context.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    // Admin xác nhận đã nhận tiền (hoặc bỏ xác nhận)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkPaid(int id, bool paid)
    {
        var order = await _context.TbOrders.FindAsync(id);
        if (order == null) return NotFound();
        if (!paid && order.PaymentMethod == "BANK" && order.OrderStatusId is 2 or 3 or 4)
        {
            TempData["OrderMsg"] = "Đơn thanh toán trước đã được xử lý. Hãy chuyển đơn về trạng thái \"Mới\" trước khi bỏ xác nhận.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Không nhận tiền cho đơn đã huỷ, kể cả khi khách vừa bấm huỷ cùng lúc
        string username = HttpContext.Session.GetString("Username");
        DateTime? paidDate = paid ? DateTime.Now : null;
        int affected = await _context.TbOrders.Where(o => o.OrderId == id && (!paid || o.OrderStatusId != 5))
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.IsPaid, paid)
                .SetProperty(o => o.PaidDate, paidDate)
                .SetProperty(o => o.ModifiedDate, DateTime.Now)
                .SetProperty(o => o.ModifiedBy, username));
        if (affected == 0)
        {
            TempData["OrderMsg"] = "Đơn này đã hủy. Hãy chuyển đơn về trạng thái \"Mới\" trước khi xác nhận đã nhận tiền.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
