using Microsoft.AspNetCore.Mvc.Rendering;
using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Models.DTOs.Catalog;

namespace JewelryStore.Web.Models.ViewModels;

public sealed record CatalogPageRow(string Id, IReadOnlyList<string> Cells, bool CanDelete);
public sealed record CatalogPageViewModel(string Kind, string Title, string Query, string Status,
    bool HasStatus, bool CanManage, IReadOnlyList<string> Headers, IReadOnlyList<CatalogPageRow> Rows);

// Only fields explicitly used by the catalog service are accepted. No stock, actor or price-derived fields.
public sealed class CatalogPageInput
{
    public string? Name { get; set; }
    public string? ReferenceId { get; set; }
    public string? Amount { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool AllowDecimal { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class CatalogPageEditorViewModel
{
    public string Kind { get; init; } = "";
    public string Title { get; init; } = "";
    public string? Id { get; init; }
    public bool IsEdit => Id is not null;
    public bool PriceLocked { get; init; }
    public int NameLimit { get; init; }
    public CatalogPageInput Input { get; init; } = new();
    public IReadOnlyList<SelectListItem> References { get; init; } = [];
}

public sealed record StockLookupPageViewModel(string Query, string? ProductTypeId, string StockLevel,
    IReadOnlyList<ProductTypeDto> Types, IReadOnlyList<ProductStockDto> Rows)
{
    public IReadOnlyList<UnitDto> Units { get; init; } = [];
    public string UnitId { get; init; } = "";
    public string Status { get; init; } = "all";
    public bool HideCost { get; init; }
    public string PurchasePrice { get; init; } = "";
    public string ProfitPercent { get; init; } = "";
    public string Quantity { get; init; } = "";
    public bool HasAdvancedFilters => UnitId.Length > 0 || Status != "all" || PurchasePrice.Length > 0 || ProfitPercent.Length > 0 || Quantity.Length > 0;
}
