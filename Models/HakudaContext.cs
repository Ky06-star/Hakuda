using Microsoft.EntityFrameworkCore;

namespace Hakuda.Models;

public class HakudaContext : DbContext
{
    public HakudaContext(DbContextOptions<HakudaContext> options) : base(options)
    {
    }

    public virtual DbSet<TbAccount> TbAccounts { get; set; }
    public virtual DbSet<TbRole> TbRoles { get; set; }
    public virtual DbSet<TbMenu> TbMenus { get; set; }
    public virtual DbSet<TbProductCategory> TbProductCategories { get; set; }
    public virtual DbSet<TbProduct> TbProducts { get; set; }
    public virtual DbSet<TbProductImage> TbProductImages { get; set; }
    public virtual DbSet<TbProductReview> TbProductReviews { get; set; }
    public virtual DbSet<TbCategory> TbCategories { get; set; }
    public virtual DbSet<TbBlog> TbBlogs { get; set; }
    public virtual DbSet<TbBlogComment> TbBlogComments { get; set; }
    public virtual DbSet<TbContact> TbContacts { get; set; }
    public virtual DbSet<TbOrderStatus> TbOrderStatuses { get; set; }
    public virtual DbSet<TbOrder> TbOrders { get; set; }
    public virtual DbSet<TbOrderDetail> TbOrderDetails { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Tên bảng, khoá chính, khoá ngoại đã khai báo bằng Data Annotations trong Entities.cs
        modelBuilder.Entity<TbOrderDetail>().Property(e => e.Price).HasColumnType("decimal(18, 0)");
        modelBuilder.Entity<TbOrder>().Property(e => e.Code).HasMaxLength(10).IsFixedLength();
        base.OnModelCreating(modelBuilder);
    }
}
