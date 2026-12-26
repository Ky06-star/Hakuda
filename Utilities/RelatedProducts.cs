using System.Text.RegularExpressions;
using Hakuda.Models;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Utilities;

// Chọn "Sản phẩm liên quan" cho trang chi tiết. Xét các sản phẩm cùng danh mục, cùng hãng hoặc cùng loại,
// xếp theo mức giống nhau; sản phẩm hết hàng luôn đứng sau sản phẩm còn mua được.
public static class RelatedProducts
{
    public static async Task<List<TbProduct>> FindAsync(HakudaContext context, TbProduct product, int count)
    {
        bool hasBrand = !string.IsNullOrEmpty(product.Brand), hasType = !string.IsNullOrEmpty(product.ProductType);
        var items = await context.TbProducts
            .Where(p => p.ProductId != product.ProductId && p.IsActive
                && ((p.CategoryProductId != null && p.CategoryProductId == product.CategoryProductId)
                    || (hasBrand && p.Brand == product.Brand) || (hasType && p.ProductType == product.ProductType)))
            // Không đọc cột Detail (nvarchar(max)) để trang tải nhanh
            .Select(p => new TbProduct
            {
                ProductId = p.ProductId, Title = p.Title, Alias = p.Alias, Image = p.Image, Price = p.Price, PriceSale = p.PriceSale,
                Quantity = p.Quantity, IsPreOrder = p.IsPreOrder, CategoryProductId = p.CategoryProductId, Brand = p.Brand, ProductType = p.ProductType
            })
            .ToListAsync();

        // Từ chung trong tên cho biết cùng nhân vật hoặc cùng series ("Robo Trái Cây", "One Piece").
        // Chỉ tính từ ít gặp, bỏ các từ sản phẩm nào cũng có như "mô hình", "chính hãng".
        var words = items.ToDictionary(p => p.ProductId, p => Words(p.Title));
        int limit = Math.Max(3, items.Count / 10);
        var keywords = Words(product.Title).Where(w => words.Values.Count(s => s.Contains(w)) <= limit).ToList();

        int Score(TbProduct p) =>
            (p.CategoryProductId == product.CategoryProductId ? 3 : 0)
            + (hasBrand && Same(p.Brand, product.Brand) ? 2 : 0)
            + (hasType && Same(p.ProductType, product.ProductType) ? 1 : 0)
            + 2 * Math.Min(3, keywords.Count(words[p.ProductId].Contains));

        return items.OrderBy(p => !p.IsPreOrder && (p.Quantity ?? 0) <= 0)
            .ThenByDescending(Score).ThenByDescending(p => p.ProductId)
            .Take(count).ToList();
    }

    // Các từ có nghĩa trong tên, không dấu; bỏ từ ngắn, số và nhãn trong ngoặc vuông như "[Cọc trước]"
    private static HashSet<string> Words(string title) =>
        Function.TitleSlugGenerationAlias(Regex.Replace(title ?? "", @"\[[^\]]*\]", " "))
            .Split('-').Where(w => w.Length >= 3 && w.Any(char.IsLetter)).ToHashSet();

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
