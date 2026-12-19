using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Common;

public interface IPeriodLockChecker
{
    Task<bool> IsDateLockedAsync(DateOnly date, CancellationToken cancellationToken = default);
    Task<AccountingPeriodStatus> GetPeriodStatusAsync(string yearMonth, CancellationToken cancellationToken = default);
}

public sealed class PeriodLockChecker : IPeriodLockChecker
{
    private readonly ISalesInventoryDbContext _db;

    public PeriodLockChecker(ISalesInventoryDbContext db)
    {
        _db = db;
    }

    public async Task<bool> IsDateLockedAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var ym = date.ToString("yyyy-MM");
        return await GetPeriodStatusAsync(ym, cancellationToken) == AccountingPeriodStatus.Locked;
    }

    public async Task<AccountingPeriodStatus> GetPeriodStatusAsync(string yearMonth, CancellationToken cancellationToken = default)
    {
        var period = await _db.AccountingPeriods
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.YearMonth == yearMonth, cancellationToken);

        return period?.Status ?? AccountingPeriodStatus.Open;
    }
}
