using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hakuda.Utilities;

namespace Hakuda.Models;

[Table("tb_Role")]
public class TbRole
{
    [Key] public int RoleId { get; set; }
    public string RoleName { get; set; }
    public string Description { get; set; }
    public virtual ICollection<TbAccount> TbAccounts { get; set; } = new List<TbAccount>();
}

[Table("tb_Account")]
public class TbAccount
{
    [Key] public int AccountId { get; set; }
    public string Username { get; set; }
    public string Password { get; set; }
    public string FullName { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public int? RoleId { get; set; }
    public DateTime? LastLogin { get; set; }
    public bool IsActive { get; set; }

    [ForeignKey("RoleId")] public virtual TbRole Role { get; set; }
}

[Table("tb_Menu")]
public class TbMenu
{
    [Key] public int MenuId { get; set; }
    [RequiredText(ErrorMessage = "Vui lòng nhập tiêu đề"), StringLength(150, ErrorMessage = "Tiêu đề tối đa {1} ký tự")]
    public string Title { get; set; }
    public string Alias { get; set; }
    public string Description { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? Levels { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? ParentId { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? Position { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }
    public bool IsActive { get; set; }
}

// Có Thương hiệu, Loại sản phẩm (hai ô nhập trong form danh mục: Areas/Admin/Views/Shared/_BrandType.cshtml)
public interface IBrandType
{
    string Brand { get; set; }
    string ProductType { get; set; }
}

[Table("tb_ProductCategory")]
public class TbProductCategory : IBrandType
{
    [Key] public int CategoryProductId { get; set; }
    [RequiredText(ErrorMessage = "Vui lòng nhập tiêu đề"), StringLength(150, ErrorMessage = "Tiêu đề tối đa {1} ký tự")]
    public string Title { get; set; }
    public string Alias { get; set; }
    public string Description { get; set; }
    public string Icon { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? Position { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? ParentId { get; set; }
    // Danh mục tự gom mọi sản phẩm có thương hiệu / loại này (xem Utilities/CategoryMatch.cs)
    [StringLength(100, ErrorMessage = "Thương hiệu tối đa {1} ký tự")]
    public string Brand { get; set; }
    [StringLength(100, ErrorMessage = "Loại sản phẩm tối đa {1} ký tự")]
    public string ProductType { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }
    public bool IsActive { get; set; }
    public virtual ICollection<TbProduct> TbProducts { get; set; } = new List<TbProduct>();
}

[Table("tb_Product")]
public class TbProduct : IBrandType
{
    [Key] public int ProductId { get; set; }
    [RequiredText(ErrorMessage = "Vui lòng nhập tiêu đề"), StringLength(250, ErrorMessage = "Tiêu đề tối đa {1} ký tự")]
    public string Title { get; set; }
    public string Alias { get; set; }
    public int? CategoryProductId { get; set; }
    [RequiredText(ErrorMessage = "Vui lòng chọn hoặc nhập thương hiệu"), StringLength(100, ErrorMessage = "Thương hiệu tối đa {1} ký tự")]
    public string Brand { get; set; }         // thương hiệu: Bandai, SNAA...
    [StringLength(100, ErrorMessage = "Loại sản phẩm tối đa {1} ký tự")]
    public string ProductType { get; set; }   // loại sản phẩm: High Grade (HG), Pokepla...
    public string Description { get; set; }
    public string Detail { get; set; }
    public string Image { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? Price { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? PriceSale { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? Quantity { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }
    public bool IsNew { get; set; }
    public bool IsBestSeller { get; set; }
    public bool IsPreOrder { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? UnitInStock { get; set; }
    public string Sku { get; set; }
    public bool IsActive { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "Không được nhập số âm")]
    public int? Star { get; set; }

    [ForeignKey("CategoryProductId")] public virtual TbProductCategory CategoryProduct { get; set; }
    public virtual ICollection<TbProductImage> TbProductImages { get; set; } = new List<TbProductImage>();
    public virtual ICollection<TbProductReview> TbProductReviews { get; set; } = new List<TbProductReview>();
}

[Table("tb_ProductImage")]
public class TbProductImage
{
    [Key] public int ImageId { get; set; }
    public int ProductId { get; set; }
    public string Image { get; set; }
    public int? Position { get; set; }
    [ForeignKey("ProductId")] public virtual TbProduct Product { get; set; }
}

[Table("tb_ProductReview")]
public class TbProductReview
{
    [Key] public int ProductReviewId { get; set; }
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string Detail { get; set; }
    public int? Star { get; set; }
    public int? ProductId { get; set; }
    public bool IsActive { get; set; }
    [ForeignKey("ProductId")] public virtual TbProduct Product { get; set; }
}

[Table("tb_Category")]
public class TbCategory
{
    [Key] public int CategoryId { get; set; }
    public string Title { get; set; }
    public string Alias { get; set; }
    public string Description { get; set; }
    public int? Position { get; set; }
    public string SeoTitle { get; set; }
    public string SeoDescription { get; set; }
    public string SeoKeywords { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }
    public virtual ICollection<TbBlog> TbBlogs { get; set; } = new List<TbBlog>();
}

[Table("tb_Blog")]
public class TbBlog
{
    [Key] public int BlogId { get; set; }
    [RequiredText(ErrorMessage = "Vui lòng nhập tiêu đề"), StringLength(250, ErrorMessage = "Tiêu đề tối đa {1} ký tự")]
    public string Title { get; set; }
    public string Alias { get; set; }
    public int? CategoryId { get; set; }
    public string Description { get; set; }
    public string Detail { get; set; }
    public string Image { get; set; }
    public string SeoTitle { get; set; }
    public string SeoDescription { get; set; }
    public string SeoKeywords { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }
    public int? AccountId { get; set; }
    public bool IsActive { get; set; }

    [ForeignKey("CategoryId")] public virtual TbCategory Category { get; set; }
    public virtual ICollection<TbBlogComment> TbBlogComments { get; set; } = new List<TbBlogComment>();
}

[Table("tb_BlogComment")]
public class TbBlogComment
{
    [Key] public int CommentId { get; set; }
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string Detail { get; set; }
    public int? BlogId { get; set; }
    public bool IsActive { get; set; }
    [ForeignKey("BlogId")] public virtual TbBlog Blog { get; set; }
}

[Table("tb_Contact")]
public class TbContact
{
    [Key] public int ContactId { get; set; }
    public string Name { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string Message { get; set; }
    public int? IsRead { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }
}

[Table("tb_OrderStatus")]
public class TbOrderStatus
{
    [Key] public int OrderStatusId { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
}

[Table("tb_Order")]
public class TbOrder
{
    [Key] public int OrderId { get; set; }
    public string Code { get; set; }
    public string CustomerName { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string Address { get; set; }
    public string Note { get; set; }
    public int? TotalAmount { get; set; }
    public int? ShippingFee { get; set; }
    public int? Quanlity { get; set; }
    public int? OrderStatusId { get; set; }
    public string PaymentMethod { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaidDate { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }

    // Đơn thanh toán trước (QR) chưa nhận được tiền: chưa được tính là đặt hàng thành công
    [NotMapped] public bool AwaitingPayment => PaymentMethod == "BANK" && !IsPaid && OrderStatusId != 5;
    [NotMapped] public string StatusName => AwaitingPayment ? "Chờ thanh toán" : OrderStatus?.Name;

    [ForeignKey("OrderStatusId")] public virtual TbOrderStatus OrderStatus { get; set; }
    public virtual ICollection<TbOrderDetail> TbOrderDetails { get; set; } = new List<TbOrderDetail>();
}

[Table("tb_OrderDetail")]
public class TbOrderDetail
{
    [Key] public int OrderDetailId { get; set; }
    public int? OrderId { get; set; }
    public int? ProductId { get; set; }
    public decimal? Price { get; set; }
    public int? Quantity { get; set; }

    [ForeignKey("OrderId")] public virtual TbOrder Order { get; set; }
    [ForeignKey("ProductId")] public virtual TbProduct Product { get; set; }
}

// Cấu hình thanh toán VietQR (đọc từ appsettings.json, mục "Payment")
public class PaymentOptions
{
    public string BankId { get; set; }
    public string AccountNo { get; set; }
    public string AccountName { get; set; }
    public string WebhookApiKey { get; set; }   // API Key của webhook SePay; để trống thì không tự xác nhận thanh toán
}