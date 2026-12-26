using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Hakuda.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Hakuda.Controllers;

// Nhận thông báo "có tiền vào" từ SePay (my.sepay.vn > Webhooks) và tự xác nhận đơn chuyển khoản VietQR.
// Chạy trên máy cá nhân thì SePay gọi vào qua địa chỉ ngrok: https://<tên miền ngrok>/api/payment/sepay
public class PaymentWebhookController : Controller
{
    private const int Cancelled = 5;

    private readonly HakudaContext _context;
    private readonly PaymentOptions _pay;
    private readonly ILogger<PaymentWebhookController> _logger;

    public PaymentWebhookController(HakudaContext context, IOptionsSnapshot<PaymentOptions> pay, ILogger<PaymentWebhookController> logger)
    {
        _context = context;
        _pay = pay.Value;
        _logger = logger;
    }

    // Các trường SePay gửi mà web cần dùng
    public class SePayTransaction
    {
        public long Id { get; set; }
        public string AccountNumber { get; set; }
        public string Content { get; set; }
        public string TransferType { get; set; }     // in = tiền vào, out = tiền ra
        public long TransferAmount { get; set; }
    }

    [HttpPost("/api/payment/sepay")]      // địa chỉ đang khai báo trong webhook "Hakuda" trên SePay
    [HttpPost("/api/thanh-toan/sepay")]
    [RequestSizeLimit(64 * 1024)]
    public async Task<IActionResult> SePay([FromBody] SePayTransaction t)
    {
        // Địa chỉ này công khai trên internet: thiếu hoặc sai khoá thì từ chối, nếu không ai cũng tự xác nhận được đơn của mình
        if (!IsFromSePay()) return StatusCode(401, new { success = false, message = "Sai API Key" });
        if (t == null) return BadRequest(new { success = false, message = "Dữ liệu không hợp lệ" });

        // Giao dịch không liên quan vẫn trả về thành công để SePay không gửi lại
        if (t.TransferType != "in" || t.AccountNumber != _pay.AccountNo) return Done();

        // Nội dung chuyển khoản có thể bị ngân hàng thêm chữ phía trước, phía sau hoặc đổi chữ hoa thường
        var codes = Regex.Matches((t.Content ?? "").ToUpperInvariant(), "(?=(HK[2-9A-HJ-NP-Z]{10}))")
            .Select(m => m.Groups[1].Value).Distinct().ToList();
        var order = await _context.TbOrders.AsNoTracking().FirstOrDefaultAsync(o => codes.Contains(o.Code));
        if (order == null)
        {
            _logger.LogWarning("SePay {Id}: nhận {Amount} nhưng không tìm thấy đơn trong nội dung chuyển khoản.", t.Id, t.TransferAmount);
            return Done();
        }
        if (order.PaymentMethod != "BANK" || order.TotalAmount is not > 0 || t.TransferAmount < order.TotalAmount)
        {
            _logger.LogWarning("SePay {Id}: nhận {Amount} cho đơn {Code} nhưng đơn cần {Total}, shop cần kiểm tra và xác nhận tay.",
                t.Id, t.TransferAmount, order.Code, order.TotalAmount);
            return Done();
        }

        // SePay có thể gửi lại cùng một giao dịch: chỉ cập nhật khi đơn chưa thanh toán và chưa huỷ
        int affected = await _context.TbOrders
            .Where(o => o.OrderId == order.OrderId && !o.IsPaid && o.OrderStatusId != Cancelled)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.IsPaid, true)
                .SetProperty(o => o.PaidDate, DateTime.Now)
                .SetProperty(o => o.ModifiedDate, DateTime.Now)
                .SetProperty(o => o.ModifiedBy, "SePay"));
        if (affected > 0) _logger.LogInformation("SePay {Id}: đơn {Code} đã thanh toán {Amount}.", t.Id, order.Code, t.TransferAmount);
        else if (!order.IsPaid) _logger.LogWarning("SePay {Id}: nhận {Amount} cho đơn {Code} đã huỷ, shop cần liên hệ khách.", t.Id, t.TransferAmount, order.Code);
        return Done();
    }

    // SePay chỉ coi là gửi thành công khi nhận được mã 200 kèm {"success": true}
    private IActionResult Done() => Json(new { success = true });

    // SePay gửi khoá trong header "Authorization: Apikey <khoá>"
    private bool IsFromSePay()
    {
        if (string.IsNullOrWhiteSpace(_pay.WebhookApiKey)) return false;
        byte[] expected = SHA256.HashData(Encoding.UTF8.GetBytes("Apikey " + _pay.WebhookApiKey.Trim()));
        byte[] actual = SHA256.HashData(Encoding.UTF8.GetBytes(Request.Headers.Authorization.ToString()));
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
