using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace Hakuda.Controllers;


public class ContactController : Controller
{
    private readonly HakudaContext _context;
    private readonly AttemptLimiter _limiter;

    public ContactController(HakudaContext context, AttemptLimiter limiter)
    {
        _context = context;
        _limiter = limiter;
    }

    [Route("/lien-he")]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost("/lien-he/gui")]
    public IActionResult Create(string name, string phone, string email, string message)
    {
        name = name?.Trim();
        phone = phone?.Trim();
        email = email?.Trim();
        string error =
            !InputCheck.IsText(name, 150) ? "Vui lòng nhập họ tên."
            : !InputCheck.IsEmail(email, 150) ? "Email không hợp lệ."
            : !InputCheck.IsPhone(phone) ? "Số điện thoại không hợp lệ."
            : !InputCheck.IsText(message, 4000) ? "Vui lòng nhập nội dung (tối đa 4000 ký tự)."
            : !_limiter.TryUse("contact:" + HttpContext.Connection.RemoteIpAddress, 5, 10) ? "Bạn gửi quá nhiều lần. Vui lòng thử lại sau ít phút."
            : null;
        if (error != null) return Json(new { status = false, message = error });

        try
        {
            TbContact contact = new TbContact();
            contact.Name = name;
            contact.Phone = phone;
            contact.Email = email;
            contact.Message = message;
            contact.IsRead = 0;
            contact.CreatedDate = DateTime.Now;
            _context.Add(contact);
            _context.SaveChanges();
            return Json(new { status = true });
        }
        catch
        {
            return Json(new { status = false });
        }
    }
}
