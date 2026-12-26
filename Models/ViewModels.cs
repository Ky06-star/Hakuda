namespace Hakuda.Models;

// Khối "Danh mục nổi bật" ở trang chủ
public class CategoryBox
{
    public TbProductCategory Category { get; set; }
    public int Count { get; set; }
    public List<TbProduct> Products { get; set; } = new List<TbProduct>();
}

// Một dòng trong bảng "Quản lý danh mục sản phẩm"
public class CategoryRow
{
    public TbProductCategory Category { get; set; }
    public string ParentTitle { get; set; }
    public int Level { get; set; }           // 0 = danh mục gốc, 1 = danh mục con...
    public int ProductCount { get; set; }    // tính cả sản phẩm của danh mục con
    public List<string> Brands { get; set; } = new List<string>();         // "Bandai (30)", nhiều sản phẩm đứng trước
    public List<string> ProductTypes { get; set; } = new List<string>();
}

// Dùng cho trang danh sách sản phẩm (collection / tìm kiếm)
public class ProductListViewModel
{
    public string Title { get; set; }
    public string Alias { get; set; }
    public string Query { get; set; }
    public List<TbProduct> Products { get; set; } = new List<TbProduct>();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalItems / (double)PageSize);
    public string Sort { get; set; }
    public string Price { get; set; }

    // Thương hiệu, loại sản phẩm đang lọc (bấm từ trang chi tiết sản phẩm)
    public string Brand { get; set; }
    public string ProductType { get; set; }
}

// Dòng trong giỏ hàng
public class CartLine
{
    public TbProduct Product { get; set; }
    public int Quantity { get; set; }
    public int UnitPrice { get; set; }
    public int? Stock { get; set; }   // null = không giới hạn (Pre-order)
    public long LineTotal => (long)UnitPrice * Quantity;   // long để số tiền lớn không bị tràn thành số âm
}

public class CartViewModel
{
    public List<CartLine> Lines { get; set; } = new List<CartLine>();
    public long Total => Lines.Sum(l => l.LineTotal);
    public int Count => Lines.Sum(l => l.Quantity);
    public bool HasPreOrder => Lines.Any(l => l.Product.IsPreOrder);   // có hàng Pre-Order thì chỉ được thanh toán trước
}

// Dùng cho trang Tổng quan của khu vực quản trị
public class DashboardViewModel
{
    // Số liệu hiện tại của cửa hàng
    public int ProductCount { get; set; }
    public int OrderCount { get; set; }
    public int ContactUnread { get; set; }
    public int BlogCount { get; set; }

    // Số liệu kinh doanh trong Days ngày gần nhất (tính theo ngày đặt hàng)
    public int Days { get; set; }
    public long Revenue { get; set; }        // đơn đã thu tiền hoặc đã hoàn thành, không tính đơn huỷ
    public long Pending { get; set; }        // đơn chưa thu tiền, không tính đơn huỷ
    public int PeriodOrders { get; set; }
    public int CancelledOrders { get; set; }
    public List<DailyRevenue> Daily { get; set; } = new List<DailyRevenue>();
    public List<StatusCount> Statuses { get; set; } = new List<StatusCount>();
    public List<TopProduct> TopProducts { get; set; } = new List<TopProduct>();

    // Tồn kho hiện tại (sản phẩm đang hiện, không tính Pre-order)
    public int SoldOutCount { get; set; }
    public int LowStockCount { get; set; }
    public List<TbProduct> LowStock { get; set; } = new List<TbProduct>();

    public List<TbOrder> LatestOrders { get; set; } = new List<TbOrder>();
}

public class DailyRevenue
{
    public DateTime Date { get; set; }
    public long Amount { get; set; }
    public int Orders { get; set; }
}

public class StatusCount
{
    public string Name { get; set; }
    public int Count { get; set; }
}

public class TopProduct
{
    public int ProductId { get; set; }
    public string Title { get; set; }
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
}

// Dùng cho ViewComponent Product
public class ProductListComponentModel
{
    public IEnumerable<TbProduct> Products { get; set; }
    public string Wrapper { get; set; }
}

// Trang duyệt đánh giá sản phẩm và bình luận bài viết trong khu vực quản trị
public class FeedbackItem
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Detail { get; set; }
    public int? Star { get; set; }
    public DateTime? CreatedDate { get; set; }
    public bool IsActive { get; set; }
    public string TargetTitle { get; set; }
    public string TargetUrl { get; set; }
}

public class FeedbackViewModel
{
    public string Type { get; set; }              // "product" hoặc "blog"
    public List<FeedbackItem> Items { get; set; }
    public int WaitingProduct { get; set; }
    public int WaitingBlog { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}

// Danh sách đơn hàng trong trang quản trị, kèm các điều kiện đang lọc
public class OrderListViewModel
{
    public List<TbOrder> Items { get; set; }
    public List<TbOrderStatus> Statuses { get; set; }
    public int? Status { get; set; }
    public string Q { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string Account { get; set; }
    public int Total { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public bool HasFilter => !string.IsNullOrEmpty(Q) || From != null || To != null || !string.IsNullOrEmpty(Account);
}

public class AccountListViewModel
{
    public List<TbAccount> Items { get; set; }
    public List<TbRole> Roles { get; set; }
    public Dictionary<string, int> OrderCounts { get; set; }
    public string Q { get; set; }
    public int? Role { get; set; }
    public bool? Active { get; set; }
    public int Total { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}
