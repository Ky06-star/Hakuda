using System.Security.Cryptography;
using System.Text;

namespace Hakuda.Utilities;

// Mật khẩu lưu dạng "$1" + base64(12 byte muối + 24 byte băm PBKDF2-SHA512) = 50 ký tự, vừa cột Password nvarchar(50).
// Tài khoản cũ còn lưu MD5 vẫn đăng nhập được và được đổi sang dạng mới ngay lần đăng nhập đó.
public static class PasswordHelper
{
    public const int MinLength = 8;

    private const string Prefix = "$1";
    private const int SaltSize = 12, HashSize = 24, Iterations = 210_000;

    // Dùng khi tên đăng nhập không tồn tại, để thời gian trả lời không cho biết tài khoản có thật hay không
    private static readonly string Dummy = Hash(Guid.NewGuid().ToString());

    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        return Prefix + Convert.ToBase64String([.. salt, .. Derive(password, salt)]);
    }

    public static bool Verify(string password, string stored)
    {
        if (IsLegacy(stored))
        {
            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(HashMD5.GetMD5(password)), Encoding.ASCII.GetBytes(stored.ToLowerInvariant()));
        }

        bool known = stored != null && stored.StartsWith(Prefix);
        var data = new byte[SaltSize + HashSize];
        if (!Convert.TryFromBase64String((known ? stored : Dummy)[Prefix.Length..], data, out int n) || n != data.Length) return false;
        bool match = CryptographicOperations.FixedTimeEquals(Derive(password, data[..SaltSize]), data[SaltSize..]);
        return known && match;
    }

    public static bool IsLegacy(string stored) => stored?.Length == 32;

    // Dấu vết của mật khẩu, lưu trong phiên đăng nhập để nhận ra mật khẩu đã bị đổi
    public static string Stamp(string stored) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(stored ?? "")))[..16];

    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password ?? "", salt, Iterations, HashAlgorithmName.SHA512, HashSize);
}
