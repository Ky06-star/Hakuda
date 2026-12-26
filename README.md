# HAKUDA Hobby Store – ASP.NET Core MVC (.NET 10)

Chuyển bản HTML `hakudastore_clone` sang ASP.NET Core MVC theo quy trình Bài thực hành 1 → 13.

## Chạy thử
1. Mở SQL Server Management Studio, chạy file `Database/Hakuda.sql` (tạo database **Hakuda** + dữ liệu mẫu: 220 sản phẩm, 9 danh mục, menu, 5 bài viết).
2. Mở `Hakuda.csproj` bằng Visual Studio 2022/2026, sửa `Data Source` trong `appsettings.json` cho đúng tên máy chủ SQL của bạn.
3. Nhấn F5.
   - Cửa hàng: `/`
   - Quản trị: `/Admin` → đăng nhập `admin` / `123456`

## Đưa web ra internet bằng ngrok và tự xác nhận chuyển khoản
1. Cài ngrok: `winget install ngrok -s msstore`, đăng ký tài khoản ngrok rồi chạy `ngrok config add-authtoken <token>` (chỉ làm một lần).
2. Trong Visual Studio chọn cấu hình chạy **Hakuda (ngrok)** (cùng cổng 64381 nhưng không hiện chi tiết lỗi cho người ngoài), rồi chạy web.
3. Mở terminal: `ngrok http https://localhost:64381`. Địa chỉ ở dòng *Forwarding* là địa chỉ web trên internet.
4. Vào my.sepay.vn, liên kết tài khoản ngân hàng ghi trong mục `Payment` của `appsettings.json`, rồi vào Webhooks > Thêm webhook:
   - Sự kiện: *Có tiền vào*; định dạng dữ liệu: JSON
   - URL: `https://<địa chỉ ngrok>/api/payment/sepay`
   - Bảo mật: *API Key*
5. Chép API Key đó vào `Payment:WebhookApiKey` trong `appsettings.json`, rồi chạy lại web.

Khách chuyển đủ tiền và đúng nội dung mã đơn thì đơn tự thành "Đã thanh toán". Chuyển thiếu, sai nội dung hoặc đơn đã hủy thì shop tự kiểm tra và xác nhận tay như trước. Code: `Controllers/PaymentWebhookController.cs`.

## Ánh xạ với các bài thực hành
| Bài | Nội dung | File chính |
|---|---|---|
| 2 | CSDL (theo Harmic) | `Database/Hakuda.sql` |
| 3 | Ghép template, Area Admin | `Views/Shared/_Layout.cshtml`, `Areas/Admin`, `Program.cs` |
| 4 | Kết nối DB, menu | `Models/*`, `ViewComponents/MenuTopViewComponent.cs` |
| 5, 6 | Product, Blog, Category, sản phẩm mới | `ViewComponents/*`, `Controllers/HomeController.cs`, `Views/Home/Index.cshtml` |
| 7, 8 | Chi tiết sản phẩm / bài viết | `ProductController`, `BlogController`, `Utilities/Function.cs` |
| 9, 10 | Quản lý Menu, Sản phẩm (+ danh mục, bài viết) | `Areas/Admin/Controllers/*`, `Areas/Admin/Views/*` |
| 11 | Quản lý ảnh (elFinder, Summernote) | `FileSystemController`, `FileManagerController`, `_Editors.cshtml` |
| 12 | Gửi liên hệ | `ContactController`, `Views/Contact/Index.cshtml` |
| 13 | Đăng ký, đăng nhập, đăng xuất | `AccountController` (cửa hàng), `Areas/Admin/Controllers/LoginController` + `HomeController.Logout` |
| thêm | Giỏ hàng, đặt hàng, tìm kiếm, lọc giá, phân trang | `CartController`, `CategoryController` |

## Khác biệt so với đề bài (có chủ đích)
- Bảng bổ sung: `tb_Product.Brand` (thương hiệu) và `tb_Product.ProductType` (loại sản phẩm) – chạy `Database/ThemThuongHieuLoaiSanPham.sql` để thêm vào database cũ, sau đó chạy `Database/ThemDanhMucThuongHieuLoai.sql` để thêm danh mục theo thương hiệu và loại (hai cột cùng tên trong `tb_ProductCategory`: danh mục tự gom sản phẩm có thương hiệu/loại đó), rồi chạy `Database/SapXepDanhMucMenu.sql` để xếp danh mục 3 cấp, sản phẩm và menu dùng chung một danh sách; `tb_Product.Sku`, `tb_Product.IsPreOrder`, `tb_ProductCategory.ParentId`, và bảng `tb_ProductImage` (nhiều ảnh cho một sản phẩm).
- `tb_Account.LastLogin` dùng `datetime` (bản gốc `nchar(10)` không lưu được ngày giờ).
- Đăng nhập lưu bằng **Session** thay cho biến `static` (biến static dùng chung cho mọi người dùng nên người này đăng nhập sẽ làm người khác bị đăng nhập theo). Kiểm tra đăng nhập bằng `[AdminAuthorize]` thay cho `if` trong từng Index.
- Sinh alias bằng hàm tự viết (`Function.TitleSlugGenerationAlias`) nên không cần gói SlugGenerator; phân trang tự viết nên không cần X.PagedList.
- Giao diện Admin dùng AdminLTE/Bootstrap/Summernote/elFinder qua CDN (bạn chưa gửi template AdminLTE). Muốn chạy offline, tải về wwwroot/admin và đổi đường dẫn trong `Areas/Admin/Views/Shared/_Layout.cshtml` và `_Editors.cshtml`.
- Không có trang Admin Register (ai đăng ký cũng thành admin là không an toàn); khách đăng ký ở `/dang-ky` (RoleId = 2). Mật khẩu băm bằng PBKDF2 có muối (`Utilities/PasswordHelper.cs`); tài khoản cũ còn lưu MD5 theo bài 13 vẫn đăng nhập được và tự đổi sang dạng mới ở lần đăng nhập đó.
- Form thêm/sửa sản phẩm: chọn Thương hiệu và một trong bốn ô Model Kit, Metal Build, Phụ trợ, Figure; thương hiệu và model kit mới được tự tạo danh mục (`Utilities/ProductGroups.cs`). Mỗi mục menu con dẫn tới một danh mục cùng tên. Tìm kiếm so khớp tên, SKU và thương hiệu (`tb_Product.Brand`).

## Lưu ý
Code được viết mà chưa thể biên dịch trong môi trường tạo ra nó (không có .NET SDK). Nếu Visual Studio báo lỗi build/Razor, gửi lại nội dung lỗi để sửa.
