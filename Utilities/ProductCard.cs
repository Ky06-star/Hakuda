using System.Linq.Expressions;
using Hakuda.Models;

namespace Hakuda.Utilities;

// Chỉ lấy các cột mà thẻ sản phẩm (_ProductItem.cshtml) và ô danh mục ở trang chủ cần.
// Không đọc cột Detail (nvarchar(max)) vì đọc cột này cho cả danh sách làm trang chủ rất chậm.
public static class ProductCard
{
    public static readonly Expression<Func<TbProduct, TbProduct>> Columns = p => new TbProduct
    {
        ProductId = p.ProductId,
        Title = p.Title,
        Alias = p.Alias,
        Image = p.Image,
        Price = p.Price,
        PriceSale = p.PriceSale,
        Quantity = p.Quantity,
        IsPreOrder = p.IsPreOrder
    };
}
