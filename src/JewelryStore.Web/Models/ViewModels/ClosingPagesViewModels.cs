using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Reports;

namespace JewelryStore.Web.Models.ViewModels;

public sealed class StocktakePageInput
{
    public string? VoucherCode { get; set; }
    public string? StocktakeDate { get; set; }
    public string? Note { get; set; }
    public List<StocktakePageLineInput> Lines { get; set; } = [];
}

public sealed class StocktakePageLineInput
{
    public string? ProductId { get; set; }
    public string? ActualQuantity { get; set; }
    public string? Reason { get; set; }
}

public sealed record StocktakeListPage(StocktakeFilterRequest Filter, IReadOnlyList<StocktakeDto> Rows);
public sealed record StocktakeEditorPage(StocktakePageInput Input, IReadOnlyList<ProductStockDto> Products,
    bool PeriodOpen, string Today)
{
    public bool IsEdit { get; init; }
    /// <summary>Sản phẩm bắt buộc có trên phiếu vì còn tồn hệ thống; không cho xóa dòng.</summary>
    public required IReadOnlySet<string> RequiredProductIds { get; init; }
    public required IReadOnlyDictionary<string, PreviousDifferenceDto> PreviousDifferences { get; init; }
}
public sealed record StocktakeDetailPage(StocktakeDto Receipt, bool CanConfirm)
{
    public bool CanEdit { get; init; }
    public required IReadOnlyDictionary<string, PreviousDifferenceDto> PreviousDifferences { get; init; }
    public bool PendingBlockedByClosedPeriod { get; init; }
}
public sealed record RevenuePage(string YearMonth, CombinedRevenueReport? Report);
public sealed record PeriodPage(string YearMonth, AccountingPeriodDto? Period, bool IsFuture, bool NotEnded);
public sealed record ServiceRulePage(string Percent, string? Note, bool HasSettings);
