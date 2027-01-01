using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Reports;

public sealed record RevenueDisplayRow(DateOnly Date, int Count, decimal Revenue, decimal SharePercent);
public sealed record CombinedRevenueReport(string YearMonth, AccountingPeriodStatus Status,
    IReadOnlyList<RevenueDisplayRow> Sales, IReadOnlyList<RevenueDisplayRow> Services)
{
    public bool IsSnapshot => Status != AccountingPeriodStatus.Open;
    public decimal SalesTotal => Sales.Sum(x => x.Revenue);
    public decimal ServiceTotal => Services.Sum(x => x.Revenue);
    public decimal Total => SalesTotal + ServiceTotal;
}

// BM14: load both sections under the same transaction. Reuse exactly the live
// aggregation used when closing a period; never recompute closed data from receipts.
public static class CombinedRevenueReportQuery
{
    public static async Task<ServiceResult<CombinedRevenueReport>> LoadAsync(ApplicationDbContext db,
        ICurrentUserAccessor currentUser, string yearMonth, CancellationToken ct)
    {
        if (!ValidationHelpers.TryParseYearMonth(yearMonth, out var first, out _, out var normalized))
            return ServiceResult<CombinedRevenueReport>.Validation("Tháng báo cáo phải có dạng yyyy-MM.");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, ct);
        if (!access.Succeeded)
            return ServiceResult<CombinedRevenueReport>.Fail(access.ErrorCode, access.Errors.ToArray());
        if (!actor.EffectiveCanViewRevenueReport)
            return ServiceResult<CombinedRevenueReport>.Forbidden("Bạn không có quyền xem báo cáo doanh thu.");

        var period = await db.KyKeToans.AsNoTracking().SingleOrDefaultAsync(x => x.Nam == first.Year && x.Thang == first.Month, ct);
        var status = period?.TrangThai switch
        {
            null or "Mở" => AccountingPeriodStatus.Open,
            "Đã chốt" => AccountingPeriodStatus.Closed,
            "Đã khóa" => AccountingPeriodStatus.Locked,
            _ => throw new InvalidOperationException("Trạng thái kỳ không hợp lệ.")
        };
        IReadOnlyList<RevenueSnapshotRow> rows;
        if (status == AccountingPeriodStatus.Open)
        {
            var start = first.ToDateTime(TimeOnly.MinValue);
            rows = await RevenueSnapshotQueries.ReadLiveAsync(db, start, start.AddMonths(1), ct);
        }
        else
        {
            rows = await db.BaoCaoDoanhThuNgays.AsNoTracking().Where(x => x.MaKy == period!.MaKy)
                .OrderBy(x => x.Ngay).Select(x => new RevenueSnapshotRow(x.Ngay, x.SoGiaoDichBan,
                    x.DoanhThuBan, x.SoGiaoDichDV, x.DoanhThuDV)).ToListAsync(ct);
        }
        await transaction.CommitAsync(ct);

        var salesTotal = rows.Sum(x => x.SaleRevenue);
        var serviceTotal = rows.Sum(x => x.ServiceRevenue);
        var sales = rows.Where(x => x.SaleCount > 0).Select(x => new RevenueDisplayRow(x.Date, x.SaleCount,
            x.SaleRevenue, Percent(x.SaleRevenue, salesTotal))).ToList();
        var services = rows.Where(x => x.ServiceReceiptCount > 0).Select(x => new RevenueDisplayRow(x.Date, x.ServiceReceiptCount,
            x.ServiceRevenue, Percent(x.ServiceRevenue, serviceTotal))).ToList();
        return ServiceResult<CombinedRevenueReport>.Ok(new(normalized, status, sales, services));
    }

    private static decimal Percent(decimal revenue, decimal total) => total == 0m ? 0m :
        ValidationHelpers.RoundMoney(revenue / total * 100m);
}
