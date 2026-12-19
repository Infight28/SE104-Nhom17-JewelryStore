using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IStocktakeService
{
    Task<IReadOnlyList<StockAsOfDto>> GetStockAsOfDateAsync(DateOnly stocktakeDate, CancellationToken ct = default);
    Task<IReadOnlyList<StocktakeDto>> SearchAsync(StocktakeFilterRequest filter, CancellationToken ct = default);
    Task<StocktakeDto?> GetByIdAsync(string voucherId, CancellationToken ct = default);

    Task<ServiceOperationResult<StocktakeDto>> CreateAsync(
        ActorContext actor,
        CreateStocktakeRequest request,
        CancellationToken ct = default);

    Task<ServiceOperationResult> ApproveAsync(
        ActorContext actor,
        string voucherId,
        CancellationToken ct = default);

    Task<ServiceOperationResult> RejectAsync(
        ActorContext actor,
        string voucherId,
        string reason,
        CancellationToken ct = default);
}
