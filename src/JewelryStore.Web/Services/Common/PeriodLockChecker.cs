using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Common;

public interface IPeriodLockChecker
{
    Task<bool> IsDateLockedAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<AccountingPeriodStatus> GetPeriodStatusAsync(string yearMonth, CancellationToken cancellationToken = default);
}

public sealed class PeriodLockChecker(ApplicationDbContext db) : IPeriodLockChecker
{
    // Giữ tên hàm để các Service dùng chung; kỳ đã chốt cũng không được ghi.
    public async Task<bool> IsDateLockedAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        await GetPeriodStatusAsync(date.ToString("yyyy-MM"), cancellationToken) != AccountingPeriodStatus.Open;

    public async Task<AccountingPeriodStatus> GetPeriodStatusAsync(string yearMonth, CancellationToken cancellationToken = default)
    {
        if (!ValidationHelpers.TryParseYearMonth(yearMonth, out var start, out _, out _))
            throw new ArgumentException("Tháng báo cáo không hợp lệ.", nameof(yearMonth));
        var status = await db.KyKeToans.AsNoTracking()
            .Where(k => k.Thang == start.Month && k.Nam == start.Year)
            .Select(k => k.TrangThai).SingleOrDefaultAsync(cancellationToken);
        return status switch
        {
            null or "Mở" => AccountingPeriodStatus.Open,
            "Đã chốt" => AccountingPeriodStatus.Closed,
            "Đã khóa" => AccountingPeriodStatus.Locked,
            _ => throw new InvalidOperationException("Trạng thái kỳ kế toán không hợp lệ.")
        };
    }
}
