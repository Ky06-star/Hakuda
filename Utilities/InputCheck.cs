using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Hakuda.Utilities;

// Kiểm tra dữ liệu khách gửi lên (không chỉ dựa vào kiểm tra của trình duyệt)
public static class InputCheck
{
    // Chỉ giữ chữ số và đổi +84/84 về 0 để so sánh hai số điện thoại viết khác nhau
    public static string NormalizePhone(string phone)
    {
        string digits = new((phone ?? "").Where(char.IsAsciiDigit).ToArray());
        return digits.StartsWith("84") && digits.Length == 11 ? "0" + digits[2..] : digits;
    }

    public static bool IsPhone(string phone) =>
        phone != null && phone.Length <= 15
        && phone.All(c => char.IsAsciiDigit(c) || " +.-()".Contains(c))
        && NormalizePhone(phone).Length is >= 9 and <= 11;

    public static bool IsEmail(string email, int max) =>
        email != null && email.Length <= max && new EmailAddressAttribute().IsValid(email);

    public const string UsernameRule = "Tên đăng nhập gồm 3 đến 50 ký tự: chữ không dấu, số, dấu chấm, gạch ngang hoặc gạch dưới.";

    public static bool IsUsername(string username) =>
        username != null && Regex.IsMatch(username, @"^[A-Za-z0-9._-]{3,50}\z");

    // Có nội dung và không dài quá giới hạn của cột trong cơ sở dữ liệu
    public static bool IsText(string s, int max) => !string.IsNullOrWhiteSpace(s) && s.Trim().Length <= max;
}

// Bắt buộc nhập. Không dùng [Required] vì EF sẽ coi cột là NOT NULL trong khi cơ sở dữ liệu cho phép NULL.
public class RequiredTextAttribute : ValidationAttribute
{
    public override bool IsValid(object value) => !string.IsNullOrWhiteSpace(value as string);
}
