using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

public sealed class ServiceRevenueReportService(ApplicationDbContext db, ICurrentUserAccessor currentUser,
    IClock clock) : IServiceRevenueReportService
{
    public async Task<ServiceResult<ServiceRevenueReportDto>> GetMonthlyReportAsync(
        string? yearMonth = null, CancellationToken cancellationToken = default)
    {
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
        if (!access.Succeeded) return ServiceResult<ServiceRevenueReportDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        if (!actor.EffectiveCanViewRevenueReport)
            return ServiceResult<ServiceRevenueReportDto>.Forbidden("Bạn không có quyền xem báo cáo doanh thu dịch vụ.");
        yearMonth = string.IsNullOrWhiteSpace(yearMonth) ? DateOnly.FromDateTime(BackendRules.VietnamNow(clock)).ToString("yyyy-MM") : yearMonth;
        if (!ValidationHelpers.TryParseYearMonth(yearMonth, out var first, out _, out var normalized))
            return ServiceResult<ServiceRevenueReportDto>.Validation("Tháng báo cáo phải có dạng yyyy-MM.");
        var start = first.ToDateTime(TimeOnly.MinValue);
        var end = start.AddMonths(1);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var period = await db.KyKeToans.AsNoTracking().SingleOrDefaultAsync(x => x.Nam == first.Year && x.Thang == first.Month, cancellationToken);
        var status = period?.TrangThai switch
        {
            "Đã chốt" => AccountingPeriodStatus.Closed,
            "Đã khóa" => AccountingPeriodStatus.Locked,
            _ => AccountingPeriodStatus.Open
        };
        List<DailyServiceRevenueDto> rows;
        if (status != AccountingPeriodStatus.Open)
        {
            rows = await db.BaoCaoDoanhThuNgays.AsNoTracking()
                .Where(x => x.MaKy == period!.MaKy && x.SoGiaoDichDV > 0).OrderBy(x => x.Ngay)
                .Select(x => new DailyServiceRevenueDto(x.Ngay, x.SoGiaoDichDV, x.DoanhThuDV, 0m)).ToListAsync(cancellationToken);
        }
        else
        {
            var receipts = await db.ThuTienDichVus.AsNoTracking().Where(x => x.NgayThu >= start && x.NgayThu < end)
                .Select(x => new { x.NgayThu, x.SoTienThu }).ToListAsync(cancellationToken);
            rows = receipts.GroupBy(x => DateOnly.FromDateTime(x.NgayThu)).OrderBy(g => g.Key)
                .Select(g => new DailyServiceRevenueDto(g.Key, g.Count(), g.Sum(x => x.SoTienThu), 0m)).ToList();
        }
        await transaction.CommitAsync(cancellationToken);
        var total = rows.Sum(x => x.Revenue);
        rows = rows.Select(x => x with { Percentage = total == 0 ? 0m : ValidationHelpers.RoundMoney(x.Revenue / total * 100m) }).ToList();
        return ServiceResult<ServiceRevenueReportDto>.Ok(new(normalized, status, status != AccountingPeriodStatus.Open,
            rows.Sum(x => x.TransactionCount), total, rows));
    }
}

internal record RevenueSnapshotRow(DateOnly Date, int SaleCount, decimal SaleRevenue, int ServiceReceiptCount, decimal ServiceRevenue);

internal static class RevenueSnapshotQueries
{
    internal static async Task<IReadOnlyList<RevenueSnapshotRow>> ReadLiveAsync(ApplicationDbContext db,
        DateTime start, DateTime endExclusive, CancellationToken cancellationToken)
    {
        var sales = await db.PhieuBanHangs.AsNoTracking().Where(x => x.NgayLap >= start && x.NgayLap < endExclusive)
            .Select(x => new { x.NgayLap, x.TongTien }).ToListAsync(cancellationToken);
        var receipts = await db.ThuTienDichVus.AsNoTracking().Where(x => x.NgayThu >= start && x.NgayThu < endExclusive)
            .Select(x => new { x.NgayThu, x.SoTienThu }).ToListAsync(cancellationToken);
        var saleDays = sales.GroupBy(x => DateOnly.FromDateTime(x.NgayLap))
            .ToDictionary(g => g.Key, g => new { Count = g.Count(), Revenue = g.Sum(x => x.TongTien) });
        var serviceDays = receipts.GroupBy(x => DateOnly.FromDateTime(x.NgayThu))
            .ToDictionary(g => g.Key, g => new { Count = g.Count(), Revenue = g.Sum(x => x.SoTienThu) });
        return saleDays.Keys.Union(serviceDays.Keys).Order().Select(day =>
        {
            var sale = saleDays.GetValueOrDefault(day);
            var service = serviceDays.GetValueOrDefault(day);
            return new RevenueSnapshotRow(day, sale?.Count ?? 0, sale?.Revenue ?? 0m, service?.Count ?? 0, service?.Revenue ?? 0m);
        }).ToList();
    }
}
