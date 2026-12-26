using Microsoft.Extensions.Caching.Memory;

namespace Hakuda.Utilities;

// Đếm số lần thử trong một khoảng thời gian (đăng nhập sai, tra cứu đơn, gửi đánh giá...)
public class AttemptLimiter
{
    private readonly IMemoryCache _cache;
    private readonly object _lock = new();

    public AttemptLimiter(IMemoryCache cache)
    {
        _cache = cache;
    }

    // Ghi nhận một lần thử; trả về false khi đã vượt quá số lần cho phép
    public bool TryUse(string key, int max, int minutes)
    {
        lock (_lock)
        {
            var counter = _cache.GetOrCreate("limit:" + key, e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(minutes);
                return new int[1];
            });
            return ++counter[0] <= max;
        }
    }

    public void Reset(string key) => _cache.Remove("limit:" + key);
}
