using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Common;

public static class BackendRules
{
    public static DateTime VietnamNow(IClock clock)
    {
        var now = clock.UtcNow.AddHours(7);
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Unspecified);
    }

    public static async Task<ServiceResult> ValidateActorAsync(ApplicationDbContext db, ActorContext actor, CancellationToken cancellationToken = default)
    {
        if (!actor.IsAuthenticated)
            return ServiceResult.Forbidden("Bạn cần đăng nhập bằng tài khoản hợp lệ.");
        var role = actor.Role switch
        {
            UserRole.Manager => "QuanLy",
            UserRole.SalesStaff => "NhanVienBanHang",
            UserRole.WarehouseStaff => "NhanVienKho",
            _ => string.Empty
        };
        var active = await db.NguoiDungs.AsNoTracking().AnyAsync(
            u => u.MaNV == actor.UserId && u.VaiTro == role && u.TinhTrang == "Đang làm việc", cancellationToken);
        return active ? ServiceResult.Ok() : ServiceResult.Forbidden("Tài khoản hoặc vai trò không còn hợp lệ.");
    }
}
