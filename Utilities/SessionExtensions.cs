using System.Text.Json;
using Hakuda.Models;

namespace Hakuda.Utilities;

public class CartItem
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public static class SessionExtensions
{
    public static void SetObject<T>(this ISession session, string key, T value)
    {
        session.SetString(key, JsonSerializer.Serialize(value));
    }

    public static T GetObject<T>(this ISession session, string key)
    {
        var json = session.GetString(key);
        return json == null ? default : JsonSerializer.Deserialize<T>(json);
    }

    // Giỏ hàng lưu trong Session
    public static List<CartItem> GetCart(this ISession session)
    {
        return session.GetObject<List<CartItem>>("cart") ?? new List<CartItem>();
    }

    public static void SaveCart(this ISession session, List<CartItem> cart)
    {
        session.SetObject("cart", cart);
    }

    // Mã các đơn do chính khách này tạo (chỉ người tạo đơn mới được tự huỷ)
    public static List<string> GetMyOrders(this ISession session)
    {
        return session.GetObject<List<string>>("myOrders") ?? new List<string>();
    }

    public static void AddMyOrder(this ISession session, string code)
    {
        var list = session.GetMyOrders();
        list.Add(code);
        session.SetObject("myOrders", list);
    }

    // Người đặt đơn: đặt trong phiên này, hoặc đặt bằng tài khoản đang đăng nhập (TbOrder.CreatedBy = tên đăng nhập)
    public static bool OwnsOrder(this ISession session, TbOrder order)
    {
        return session.GetMyOrders().Contains(order.Code)
            || (order.CreatedBy != null && order.CreatedBy == session.GetString("CustomerUsername"));
    }

    // Đơn hàng có tên, số điện thoại, địa chỉ của khách: chỉ người đặt đơn, người đã nhập đúng
    // số điện thoại của đơn, hoặc nhân viên quản trị mới được xem
    public static bool CanViewOrder(this ISession session, TbOrder order)
    {
        return session.GetInt32("RoleId") is Roles.Admin or Roles.Manager
            || session.OwnsOrder(order)
            || (session.GetObject<List<string>>("verifiedOrders")?.Contains(order.Code) ?? false);
    }

    public static void SignInCustomer(this ISession session, TbAccount acc)
    {
        session.SetInt32("CustomerId", acc.AccountId);
        session.SetString("CustomerStamp", PasswordHelper.Stamp(acc.Password));
        session.SetString("CustomerUsername", acc.Username);
        session.SetString("CustomerName", string.IsNullOrWhiteSpace(acc.FullName) ? acc.Username : acc.FullName);
    }

    // Xóa cả danh sách đơn đã xem để người dùng chung máy không mở lại được
    public static void SignOutCustomer(this ISession session)
    {
        foreach (var key in new[] { "CustomerId", "CustomerStamp", "CustomerUsername", "CustomerName", "myOrders", "verifiedOrders" }) session.Remove(key);
    }

    public static void AddVerifiedOrder(this ISession session, string code)
    {
        var list = session.GetObject<List<string>>("verifiedOrders") ?? new List<string>();
        list.Add(code);
        session.SetObject("verifiedOrders", list);
    }

    // Lưu thông tin nhân viên (Admin, Quản lý) vừa đăng nhập
    public static void SignInStaff(this ISession session, TbAccount acc)
    {
        session.SetInt32("AccountId", acc.AccountId);
        session.SetString("StaffStamp", PasswordHelper.Stamp(acc.Password));
        session.SetInt32("RoleId", acc.RoleId ?? 0);
        session.SetString("Username", acc.Username);
        session.SetString("FullName", acc.FullName ?? acc.Username);
    }

    public static void SignOutStaff(this ISession session)
    {
        foreach (var key in new[] { "AccountId", "StaffStamp", "RoleId", "Username", "FullName" }) session.Remove(key);
    }
}
