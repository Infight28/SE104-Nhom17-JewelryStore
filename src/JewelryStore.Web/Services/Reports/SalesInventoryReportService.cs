using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Reports;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Reports;

public interface ISalesInventoryReportService
{
    Task<ServiceResult<MonthlyInventoryReportDto>> GetMonthlyInventoryReportAsync(string? yearMonth = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<MonthlySalesRevenueReportDto>> GetMonthlySalesRevenueReportAsync(string? yearMonth = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<MonthlyPurchaseReportDto>> GetMonthlyPurchaseReportAsync(string? yearMonth = null, CancellationToken cancellationToken = default);
}

public sealed class SalesInventoryReportService(ApplicationDbContext db, ICurrentUserAccessor currentUser, IClock clock) : ISalesInventoryReportService
{
    public async Task<ServiceResult<MonthlyInventoryReportDto>> GetMonthlyInventoryReportAsync(string? yearMonth = null, CancellationToken cancellationToken = default)
    {
        var access = await CheckInventoryAccessAsync(cancellationToken);
        if (!access.Succeeded) return ServiceResult<MonthlyInventoryReportDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        if (!TryMonth(yearMonth, out var start, out var end, out var normalized))
            return ServiceResult<MonthlyInventoryReportDto>.Validation("Tháng báo cáo phải có dạng yyyy-MM.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var period = await db.KyKeToans.AsNoTracking().SingleOrDefaultAsync(x => x.Nam == start.Year && x.Thang == start.Month, cancellationToken);
        var status = Status(period?.TrangThai);
        var isSnapshot = status != AccountingPeriodStatus.Open;
        var rows = isSnapshot
            ? await InventoryQueries.ReadSnapshotAsync(db, period!.MaKy, cancellationToken)
            : await InventoryQueries.ReadLiveAsync(db, start, end, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<MonthlyInventoryReportDto>.Ok(new(normalized, status, isSnapshot, rows));
    }

    public async Task<ServiceResult<MonthlySalesRevenueReportDto>> GetMonthlySalesRevenueReportAsync(string? yearMonth = null, CancellationToken cancellationToken = default)
    {
        var access = await CheckManagerAsync(cancellationToken);
        if (!access.Succeeded) return ServiceResult<MonthlySalesRevenueReportDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        if (!TryMonth(yearMonth, out var start, out var end, out var normalized))
            return ServiceResult<MonthlySalesRevenueReportDto>.Validation("Tháng báo cáo phải có dạng yyyy-MM.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var period = await db.KyKeToans.AsNoTracking().SingleOrDefaultAsync(x => x.Nam == start.Year && x.Thang == start.Month, cancellationToken);
        var status = Status(period?.TrangThai);
        var isSnapshot = status != AccountingPeriodStatus.Open;
        List<DailySalesRevenueRowDto> rows;
        if (isSnapshot)
        {
            rows = await db.BaoCaoDoanhThuNgays.AsNoTracking().Where(x => x.MaKy == period!.MaKy && x.SoGiaoDichBan > 0)
                .OrderBy(x => x.Ngay).Select(x => new DailySalesRevenueRowDto(x.Ngay, x.SoGiaoDichBan, x.DoanhThuBan, 0m))
                .ToListAsync(cancellationToken);
        }
        else
        {
            var sales = await db.PhieuBanHangs.AsNoTracking().Where(x => x.NgayLap >= start && x.NgayLap < end)
                .Select(x => new { x.NgayLap, x.TongTien }).ToListAsync(cancellationToken);
            rows = sales.GroupBy(x => DateOnly.FromDateTime(x.NgayLap)).OrderBy(g => g.Key)
                .Select(g => new DailySalesRevenueRowDto(g.Key, g.Count(), g.Sum(x => x.TongTien), 0m)).ToList();
        }
        await transaction.CommitAsync(cancellationToken);
        var total = rows.Sum(x => x.Revenue);
        rows = rows.Select(x => x with { SharePercent = total == 0 ? 0 : ValidationHelpers.RoundMoney(x.Revenue / total * 100m) }).ToList();
        return ServiceResult<MonthlySalesRevenueReportDto>.Ok(new(normalized, status, isSnapshot,
            rows.Sum(x => x.SalesReceiptCount), total, rows));
    }

    public async Task<ServiceResult<MonthlyPurchaseReportDto>> GetMonthlyPurchaseReportAsync(string? yearMonth = null, CancellationToken cancellationToken = default)
    {
        var access = await CheckAccessAsync(cancellationToken);
        if (!access.Succeeded) return ServiceResult<MonthlyPurchaseReportDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        if (!TryMonth(yearMonth, out var start, out var end, out var normalized))
            return ServiceResult<MonthlyPurchaseReportDto>.Validation("Tháng báo cáo phải có dạng yyyy-MM.");

        var purchases = await db.PhieuMuaHangs.AsNoTracking().Include(x => x.NhaCungCap).Include(x => x.ChiTiets)
            .Where(x => (x.TrangThaiXuLy == "Đã duyệt" && x.NgayXuLy >= start && x.NgayXuLy < end) ||
                (x.TrangThaiXuLy == "Chờ duyệt" && x.NgayLap >= start && x.NgayLap < end))
            .ToListAsync(cancellationToken);
        var rows = purchases.GroupBy(x => new { x.MaNCC, x.NhaCungCap.TenNCC }).OrderBy(g => g.Key.MaNCC)
            .Select(g => new MonthlyPurchaseSupplierSummaryDto(g.Key.MaNCC, g.Key.TenNCC,
                g.Count(x => x.TrangThaiXuLy == "Đã duyệt"),
                g.Where(x => x.TrangThaiXuLy == "Đã duyệt").Sum(x => x.ChiTiets.Sum(l => ValidationHelpers.RoundMoney(l.SoLuong * l.DonGiaMua))),
                g.Count(x => x.TrangThaiXuLy == "Chờ duyệt"),
                g.Where(x => x.TrangThaiXuLy == "Chờ duyệt").Sum(x => x.ChiTiets.Sum(l => ValidationHelpers.RoundMoney(l.SoLuong * l.DonGiaMua)))))
            .ToList();
        var period = await db.KyKeToans.AsNoTracking().SingleOrDefaultAsync(x => x.Nam == start.Year && x.Thang == start.Month, cancellationToken);
        return ServiceResult<MonthlyPurchaseReportDto>.Ok(new(normalized, Status(period?.TrangThai),
            rows.Sum(x => x.ApprovedReceiptCount), rows.Sum(x => x.ApprovedTotalAmount),
            rows.Sum(x => x.PendingReceiptCount), rows.Sum(x => x.PendingTotalAmount), rows));
    }

    private async Task<ServiceResult> CheckInventoryAccessAsync(CancellationToken cancellationToken)
    {
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
        if (!access.Succeeded) return access;
        return actor.EffectiveCanViewInventoryReport
            ? ServiceResult.Ok()
            : ServiceResult.Forbidden("Bạn không có quyền xem báo cáo tồn kho.");
    }

    private async Task<ServiceResult> CheckAccessAsync(CancellationToken cancellationToken)
    {
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
        if (!access.Succeeded) return access;
        return actor.EffectiveCanViewRevenueReport ? ServiceResult.Ok() : ServiceResult.Forbidden("Bạn không có quyền xem báo cáo.");
    }

    // Báo cáo mua hàng gồm giá mua của cả cửa hàng, không thuộc quyền xem doanh thu.
    private async Task<ServiceResult> CheckManagerAsync(CancellationToken cancellationToken)
    {
        var access = await CheckAccessAsync(cancellationToken);
        if (!access.Succeeded) return access;
        return currentUser.GetCurrentUser().Role == UserRole.Manager
            ? ServiceResult.Ok() : ServiceResult.Forbidden("Bạn không có quyền xem báo cáo mua hàng.");
    }

    private bool TryMonth(string? yearMonth, out DateTime start, out DateTime endExclusive, out string normalized)
    {
        yearMonth = string.IsNullOrWhiteSpace(yearMonth) ? clock.Today.ToString("yyyy-MM") : yearMonth;
        if (!ValidationHelpers.TryParseYearMonth(yearMonth, out var first, out _, out normalized))
        {
            start = endExclusive = default;
            return false;
        }
        start = first.ToDateTime(TimeOnly.MinValue);
        endExclusive = start.AddMonths(1);
        return true;
    }

    private static AccountingPeriodStatus Status(string? value) => value switch
    {
        "Đã chốt" => AccountingPeriodStatus.Closed,
        "Đã khóa" => AccountingPeriodStatus.Locked,
        _ => AccountingPeriodStatus.Open
    };
}
