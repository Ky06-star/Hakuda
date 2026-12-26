using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Hakuda.Models;

namespace Hakuda.Utilities;

public class Function
{
    
    public static string TitleSlugGenerationAlias(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return string.Empty;

        string s = title.Trim().ToLowerInvariant().Replace('đ', 'd');
        s = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in s)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        s = sb.ToString().Normalize(NormalizationForm.FormC);
        s = Regex.Replace(s, @"[^a-z0-9\s-]", " ");
        s = Regex.Replace(s, @"[\s-]+", "-").Trim('-');
        return s;
    }

    
    public static string FormatPrice(long? value)
    {
        return string.Format(new CultureInfo("vi-VN"), "{0:N0}", value ?? 0);
    }

    
    // Định dạng số tiền lớn (tổng doanh thu có thể vượt giới hạn kiểu int)
    public static string FormatMoney(decimal value)
    {
        return string.Format(new CultureInfo("vi-VN"), "{0:N0}", value);
    }


    public static string VietQrUrl(PaymentOptions pay, int amount, string code)
    {
        return $"https://img.vietqr.io/image/{pay.BankId}-{pay.AccountNo}-compact2.png" +
               $"?amount={amount}&addInfo={Uri.EscapeDataString(code ?? "")}" +
               $"&accountName={Uri.EscapeDataString(pay.AccountName ?? "")}";
    }

    
    public static int EffectivePrice(int? price, int? priceSale)
    {
        return (priceSale ?? 0) > 0 ? priceSale.Value : (price ?? 0);
    }

    
    public static int DiscountPercent(int? price, int? priceSale)
    {
        if ((priceSale ?? 0) <= 0 || (price ?? 0) <= 0 || priceSale >= price) return 0;
        return (int)Math.Round((price.Value - priceSale.Value) * 100.0 / price.Value);
    }

    
    public static string ProductUrl(string alias, int id) => $"/product/{alias}-{id}.html";
    public static string BlogUrl(string alias, int id) => $"/blog/{alias}-{id}.html";

    
    public static string PageUrl(HttpRequest req, int page)
    {
        var parts = req.Query
            .Where(k => k.Key != "page")
            .Select(k => Uri.EscapeDataString(k.Key) + "=" + Uri.EscapeDataString(k.Value.ToString()))
            .ToList();
        parts.Add("page=" + page);
        return req.Path.Value + "?" + string.Join("&", parts);
    }

    
    public static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Length <= max ? s : s.Substring(0, max).TrimEnd() + "...";
    }

    
    public static string UrlWith(HttpRequest req, string key, string value)
    {
        var parts = req.Query
            .Where(k => k.Key != key && k.Key != "page")
            .Select(k => Uri.EscapeDataString(k.Key) + "=" + Uri.EscapeDataString(k.Value.ToString()))
            .ToList();
        if (!string.IsNullOrEmpty(value)) parts.Add(Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(value));
        return req.Path.Value + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
    }
}