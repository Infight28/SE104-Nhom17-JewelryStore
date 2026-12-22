namespace JewelryStore.Web.Models.DTOs.Inventory;

public record ProductStockDto(string ProductCode, string ProductName, string ProductTypeCode,
    string ProductTypeName, string UnitName, bool AllowDecimal, decimal PurchasePrice,
    decimal SellingPrice, decimal CurrentStock, bool IsActive);

public sealed class StockFilterRequest
{
    public string? Keyword { get; set; }
    public string? ProductTypeId { get; set; }
    public bool? IsActive { get; set; }
    // avail: còn hàng, zero: hết hàng; bỏ trống để xem tất cả.
    public string? StockLevel { get; set; }
}

public record StockAsOfDateItemDto(string ProductCode, string ProductName, string UnitName,
    DateOnly AsOfDate, decimal StockQuantity);
