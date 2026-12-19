using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public sealed record ServiceCatalogSnapshot(
    string ServiceTypeId,
    string ServiceTypeName,
    decimal BaseUnitPrice,
    bool IsActive);

public interface IServiceCatalogProvider
{
    Task<ServiceCatalogSnapshot?> GetByIdAsync(string serviceTypeId, CancellationToken ct = default);
    Task<decimal> GetMinPrepayPercentAsync(CancellationToken ct = default);
}

public interface IStockLookupProvider
{
    Task<IReadOnlyList<StockAsOfDto>> GetStockAsOfDateAsync(DateOnly asOfDate, CancellationToken ct = default);
}

public interface IServiceOrderRepository
{
    Task<string> GenerateNextVoucherIdAsync(CancellationToken ct = default);
    Task<ServiceOrderDto?> GetByIdAsync(string voucherId, CancellationToken ct = default);
    Task<IReadOnlyList<ServiceOrderDto>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(ServiceOrderDto order, CancellationToken ct = default);
    Task UpdateAsync(ServiceOrderDto order, CancellationToken ct = default);
}

public interface IServicePaymentRepository
{
    Task<string> GenerateNextPaymentIdAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ServicePaymentDto>> GetByServiceVoucherIdAsync(string serviceVoucherId, CancellationToken ct = default);
    Task<IReadOnlyList<ServicePaymentDto>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(ServicePaymentDto payment, CancellationToken ct = default);
    Task UpdateAsync(ServicePaymentDto payment, CancellationToken ct = default);
}

public interface IStocktakeRepository
{
    Task<string> GenerateNextVoucherIdAsync(CancellationToken ct = default);
    Task<StocktakeDto?> GetByIdAsync(string voucherId, CancellationToken ct = default);
    Task<IReadOnlyList<StocktakeDto>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(StocktakeDto stocktake, CancellationToken ct = default);
    Task UpdateAsync(StocktakeDto stocktake, CancellationToken ct = default);
}

/// <summary>
/// Repository chỉ ghi nhận thay đổi; Service gọi SaveChangesAsync đúng 1 lần cuối thao tác
/// để phiếu + phiếu thu + dòng chi tiết được lưu nguyên tử trong cùng 1 transaction (EF SaveChanges).
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAccountingPeriodRepository
{
    Task<AccountingPeriodDto?> GetAsync(int year, int month, CancellationToken ct = default);
    Task<IReadOnlyList<AccountingPeriodDto>> GetAllAsync(CancellationToken ct = default);
    Task UpsertAsync(AccountingPeriodDto period, CancellationToken ct = default);
}
