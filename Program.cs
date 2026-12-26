using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Bài thực hành 4: kết nối cơ sở dữ liệu
builder.Services.AddDbContext<HakudaContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Bài thực hành 3: MVC + Razor runtime compilation
builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

// Session (giỏ hàng, đăng nhập)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(cfg =>
{
    cfg.Cookie.Name = "hakuda";                      // tên cookie Session
    cfg.Cookie.HttpOnly = true;
    cfg.Cookie.IsEssential = true;
    cfg.IdleTimeout = new TimeSpan(0, 30, 0);        // thời gian tồn tại của Session
});

// Cấu hình thanh toán VietQR (đọc từ appsettings.json, mục "Payment")
builder.Services.Configure<PaymentOptions>(builder.Configuration.GetSection("Payment"));
builder.Services.AddHttpClient();

// Đăng nhập và giới hạn số lần thử
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<Hakuda.Utilities.AttemptLimiter>();
builder.Services.AddScoped<Hakuda.Utilities.LoginService>();

// Khi chạy qua ngrok, mọi yêu cầu đều đến từ máy này: lấy địa chỉ thật của khách từ header ngrok gửi kèm,
// nếu không giới hạn số lần đăng nhập, bình luận... sẽ bị tính chung cho tất cả khách.
// Mặc định chỉ tin header khi yêu cầu đến từ chính máy này (localhost).
builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseMiddleware<SessionGuard>();
app.UseAuthorization();

// Bài thực hành 3: route cho Area Admin
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);

// Các trang thông tin tĩnh: /gioi-thieu, /chinh-sach-doi-tra, ...
app.MapControllerRoute(
    name: "page",
    pattern: "{alias}",
    defaults: new { controller = "Page", action = "Show" },
    constraints: new { alias = "gioi-thieu|dich-vu|huong-dan|dieu-khoan|chinh-sach|chinh-sach-bao-mat|chinh-sach-doi-tra|chinh-sach-van-chuyen" }
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();