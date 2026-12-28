using System.Globalization;
using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Reports;

// Read-only dashboard. Never accept a role or employee ID supplied by a form.
public static class DashboardPageQuery
{
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");
    private static string Count(int n) => n.ToString("N0", Vn);
    private static string Money(decimal n) => n.ToString("N2", Vn) + " đ";

    public static async Task<ServiceResult<DashboardPageViewModel>> LoadAsync(ApplicationDbContext db,
        ICurrentUserAccessor currentUser, IClock clock, CancellationToken ct)
    {
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, ct);
        if (!access.Succeeded) return ServiceResult<DashboardPageViewModel>.Fail(access.ErrorCode, access.Errors.ToArray());
        var today = clock.Today;
        var start = new DateTime(today.Year, today.Month, 1);
        var end = start.AddMonths(1);
        var metrics = new List<DashboardMetric>();
        string? period = null;
        if (actor.Role == UserRole.Manager)
        {
            // Same query as BM14: closed/locked months read the saved snapshot.
            var report = await CombinedRevenueReportQuery.LoadAsync(db, currentUser, today.ToString("yyyy-MM", CultureInfo.InvariantCulture), ct);
            if (!report.Succeeded || report.Data is null)
                return ServiceResult<DashboardPageViewModel>.Fail(report.ErrorCode, report.Errors.ToArray());
            var data = report.Data;
            period = data.Status.ToVietnameseLabel();
            metrics.Add(new("sales-revenue", "Doanh thu bán hàng", Money(data.SalesTotal), "Trong tháng hiện tại"));
            metrics.Add(new("service-revenue", "Doanh thu dịch vụ", Money(data.ServiceTotal), "Tiền dịch vụ thực thu trong tháng"));
            metrics.Add(new("purchase-pending", "Phiếu mua chờ duyệt", Count(await db.PhieuMuaHangs.AsNoTracking().CountAsync(x => x.TrangThaiXuLy == "Chờ duyệt", ct)), "Tất cả phiếu đang chờ"));
            metrics.Add(new("stocktake-pending", "Kiểm kê chờ xác nhận", Count(await db.PhieuKiemKes.AsNoTracking().CountAsync(x => x.TrangThaiXacNhan == "Chờ xác nhận", ct)), "Tất cả phiếu đang chờ"));
        }
        else if (actor.Role == UserRole.SalesStaff)
        {
            // Only this employee's work, not store-wide revenue reporting.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var ownSales = await db.PhieuBanHangs.AsNoTracking().CountAsync(x => x.MaNV_Lap == actor.UserId && x.NgayLap >= start && x.NgayLap < end, ct);
            var ownOrders = (await ServiceOrderRules.OrderQuery(db).Where(x => x.MaNV_Lap == actor.UserId).AsSplitQuery().ToListAsync(ct))
                .Select(order => ServiceOrderRules.Map(order)).ToList();
            await transaction.CommitAsync(ct);
            metrics.Add(new("my-sales", "Phiếu bán đã lập", Count(ownSales), "Phiếu của bạn trong tháng"));
            metrics.Add(new("my-services", "Phiếu dịch vụ đã lập", Count(ownOrders.Count(x => x.CreatedAt >= start && x.CreatedAt < end)), "Phiếu của bạn trong tháng"));
            metrics.Add(new("my-undelivered", "Hạng mục chưa giao", Count(ownOrders.Sum(x => x.Lines.Count(l => l.LineStatus == "Chưa giao"))), "Tất cả phiếu dịch vụ của bạn"));
            metrics.Add(new("my-outstanding", "Dịch vụ còn phải thu", Money(ownOrders.Sum(x => x.TotalRemaining)), "Số dư các phiếu của bạn, kể cả đã giao"));
        }
        else if (actor.Role == UserRole.WarehouseStaff)
        {
            var active = db.SanPhams.AsNoTracking().Where(x => x.TinhTrang == "Đang kinh doanh");
            metrics.Add(new("active-products", "Sản phẩm đang kinh doanh", Count(await active.CountAsync(ct)), "Số mã sản phẩm, không cộng khác đơn vị"));
            metrics.Add(new("out-of-stock", "Sản phẩm hết hàng", Count(await active.CountAsync(x => x.SoLuongTon == 0m, ct)), "Sản phẩm đang kinh doanh"));
            metrics.Add(new("my-pending-purchases", "Phiếu mua chờ duyệt", Count(await db.PhieuMuaHangs.AsNoTracking().CountAsync(x => x.MaNV_Lap == actor.UserId && x.TrangThaiXuLy == "Chờ duyệt", ct)), "Phiếu của bạn đang chờ"));
            metrics.Add(new("my-pending-stocktakes", "Kiểm kê chờ xác nhận", Count(await db.PhieuKiemKes.AsNoTracking().CountAsync(x => x.MaNV_KiemKe == actor.UserId && x.TrangThaiXacNhan == "Chờ xác nhận", ct)), "Phiếu của bạn đang chờ"));
        }
        else return ServiceResult<DashboardPageViewModel>.Forbidden("Vai trò không hợp lệ.");
        return ServiceResult<DashboardPageViewModel>.Ok(new(today, metrics, period));
    }
}
