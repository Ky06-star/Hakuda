using Hakuda.Models;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Utilities;

// Cập nhật tồn kho theo đơn hàng (hàng Pre-order không trừ kho)
public static class StockHelper
{
    // Hoàn lại tồn kho khi huỷ đơn
    public static async Task RestoreAsync(HakudaContext ctx, int orderId)
    {
        var details = await ctx.TbOrderDetails.Where(d => d.OrderId == orderId)
            .Select(d => new { d.ProductId, d.Quantity }).ToListAsync();
        foreach (var d in details)
        {
            if (d.ProductId == null || d.Quantity == null) continue;
            int pid = d.ProductId.Value, qty = d.Quantity.Value;
            await ctx.TbProducts.Where(p => p.ProductId == pid && !p.IsPreOrder)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Quantity, p => (p.Quantity ?? 0) + qty)
                    .SetProperty(p => p.UnitInStock, p => (p.Quantity ?? 0) + qty));
        }
    }

    // Trừ lại tồn kho khi khôi phục đơn đã huỷ; trả về false nếu không đủ hàng
    public static async Task<bool> DeductAsync(HakudaContext ctx, int orderId)
    {
        var details = await ctx.TbOrderDetails.Where(d => d.OrderId == orderId)
            .Select(d => new { d.ProductId, d.Quantity }).ToListAsync();
        foreach (var d in details)
        {
            if (d.ProductId == null || d.Quantity == null) continue;
            int pid = d.ProductId.Value, qty = d.Quantity.Value;
            int affected = await ctx.TbProducts.Where(p => p.ProductId == pid && !p.IsPreOrder && p.Quantity >= qty)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Quantity, p => p.Quantity - qty)
                    .SetProperty(p => p.UnitInStock, p => p.Quantity - qty));
            bool isPre = await ctx.TbProducts.AnyAsync(p => p.ProductId == pid && p.IsPreOrder);
            if (affected == 0 && !isPre) return false;
        }
        return true;
    }
}
