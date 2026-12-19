using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Contracts;

namespace JewelryStore.Tests.Fakes;

internal static class TestActors
{
    public static ActorContext Manager => new(
        "NV001",
        "Nguyễn Minh Quân",
        BackendRoles.Manager,
        new HashSet<string>
        {
            BackendPermissionKeys.VoucherApprove,
            BackendPermissionKeys.PeriodClose,
            BackendPermissionKeys.ReportView
        });

    public static ActorContext ManagerWithForgedCreatePerm => new(
        "NV001",
        "Nguyễn Minh Quân",
        BackendRoles.Manager,
        new HashSet<string>
        {
            BackendPermissionKeys.ServiceCreate,
            BackendPermissionKeys.StocktakeCreate,
            BackendPermissionKeys.VoucherApprove
        });

    public static ActorContext SalesStaff => new(
        "NV002",
        "Trần Thảo Vy",
        BackendRoles.SalesStaff,
        new HashSet<string> { BackendPermissionKeys.ServiceCreate });

    public static ActorContext WarehouseStaff => new(
        "NV003",
        "Lê Quốc Huy",
        BackendRoles.WarehouseStaff,
        new HashSet<string> { BackendPermissionKeys.StocktakeCreate });
}

internal sealed class FakeServiceCatalogProvider : IServiceCatalogProvider
{
    public decimal MinPrepayPercent { get; set; } = 50m;

    public Dictionary<string, ServiceCatalogSnapshot> Items { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DV001"] = new("DV001", "Đánh bóng & làm mới trang sức", 50_000m, true),
        ["DV003"] = new("DV003", "Khắc chữ laser theo yêu cầu", 100_000m, true),
        ["DV005"] = new("DV005", "Sửa, hàn, chỉnh ni tay nhẫn", 120_000m, true),
        ["DV999"] = new("DV999", "Dịch vụ ngừng hoạt động", 80_000m, false)
    };

    public Task<ServiceCatalogSnapshot?> GetByIdAsync(string serviceTypeId, CancellationToken ct = default) =>
        Task.FromResult(Items.TryGetValue(serviceTypeId, out var item) ? item : null);

    public Task<decimal> GetMinPrepayPercentAsync(CancellationToken ct = default) =>
        Task.FromResult(MinPrepayPercent);
}

internal sealed class FakeStockLookupProvider : IStockLookupProvider
{
    public List<StockAsOfDto> Snapshot { get; } =
    [
        new() { ProductId = "SP001", ProductName = "Vàng miếng SJC 999.9 (1 chỉ)", CategoryName = "Vàng miếng", UnitName = "Chỉ", AllowDecimal = true, SystemQuantity = 17.5m },
        new() { ProductId = "SP018", ProductName = "Nhẫn bạc Ý 925", CategoryName = "Nhẫn bạc", UnitName = "Chiếc", AllowDecimal = false, SystemQuantity = 22m }
    ];

    public Task<IReadOnlyList<StockAsOfDto>> GetStockAsOfDateAsync(DateOnly asOfDate, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StockAsOfDto>>(Snapshot);
}

internal sealed class InMemoryServiceOrderRepository : IServiceOrderRepository
{
    private int _seq;
    public List<ServiceOrderDto> Orders { get; } = [];

    public Task<string> GenerateNextVoucherIdAsync(CancellationToken ct = default) =>
        Task.FromResult($"PDV{++_seq:D4}");

    public Task<ServiceOrderDto?> GetByIdAsync(string voucherId, CancellationToken ct = default) =>
        Task.FromResult(Orders.FirstOrDefault(o => string.Equals(o.VoucherId, voucherId, StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<ServiceOrderDto>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ServiceOrderDto>>(Orders);

    public Task AddAsync(ServiceOrderDto order, CancellationToken ct = default)
    {
        Orders.Add(order);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(ServiceOrderDto order, CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class InMemoryServicePaymentRepository : IServicePaymentRepository
{
    private int _seq;
    public List<ServicePaymentDto> Payments { get; } = [];

    public Task<string> GenerateNextPaymentIdAsync(CancellationToken ct = default) =>
        Task.FromResult($"PT{++_seq:D4}");

    public Task<IReadOnlyList<ServicePaymentDto>> GetByServiceVoucherIdAsync(string serviceVoucherId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ServicePaymentDto>>(
            Payments.Where(p => string.Equals(p.ServiceVoucherId, serviceVoucherId, StringComparison.OrdinalIgnoreCase)).ToList());

    public Task<IReadOnlyList<ServicePaymentDto>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ServicePaymentDto>>(Payments);

    public Task AddAsync(ServicePaymentDto payment, CancellationToken ct = default)
    {
        Payments.Add(payment);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(ServicePaymentDto payment, CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class InMemoryStocktakeRepository : IStocktakeRepository
{
    private int _seq;
    public List<StocktakeDto> Stocktakes { get; } = [];

    public Task<string> GenerateNextVoucherIdAsync(CancellationToken ct = default) =>
        Task.FromResult($"KK{++_seq:D4}");

    public Task<StocktakeDto?> GetByIdAsync(string voucherId, CancellationToken ct = default) =>
        Task.FromResult(Stocktakes.FirstOrDefault(s => string.Equals(s.VoucherId, voucherId, StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<StocktakeDto>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StocktakeDto>>(Stocktakes);

    public Task AddAsync(StocktakeDto stocktake, CancellationToken ct = default)
    {
        Stocktakes.Add(stocktake);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(StocktakeDto stocktake, CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class InMemoryAccountingPeriodRepository : IAccountingPeriodRepository
{
    private readonly Dictionary<(int Year, int Month), AccountingPeriodDto> _periods = [];

    public Task<AccountingPeriodDto?> GetAsync(int year, int month, CancellationToken ct = default) =>
        Task.FromResult(_periods.TryGetValue((year, month), out var p) ? p : null);

    public Task<IReadOnlyList<AccountingPeriodDto>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AccountingPeriodDto>>(_periods.Values.ToList());

    public Task UpsertAsync(AccountingPeriodDto period, CancellationToken ct = default)
    {
        _periods[(period.Year, period.Month)] = period;
        return Task.CompletedTask;
    }
}

internal sealed class NoopUnitOfWork : IUnitOfWork
{
    public static readonly NoopUnitOfWork Instance = new();

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
}
