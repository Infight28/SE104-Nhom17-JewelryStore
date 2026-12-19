using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Inventory;

public record ProductStockDto(
    int ProductId,
    string ProductCode,
    string ProductName,
    int ProductTypeId,
    string ProductTypeName,
    string UnitName,
    bool AllowDecimal,
    decimal PurchasePrice,
    decimal SellingPrice,
    decimal OpeningStock,
    decimal CurrentStock,
    decimal StockValue,
    bool IsLowStock,
    bool IsActive);

public class StockFilterRequest
{
    public string? Keyword { get; set; }
    public int? ProductTypeId { get; set; }
    public bool? IsActive { get; set; }

    /// <summary>
    /// "low" (<= minStockWarn), "avail" (> 0), "zero" (== 0), hoặc null/empty = tất cả.
    /// </summary>
    public string? StockLevel { get; set; }

    public decimal LowStockThreshold { get; set; } = 3m;
}

public record StockAsOfDateItemDto(
    int ProductId,
    string ProductCode,
    string ProductName,
    string UnitName,
    bool AllowDecimal,
    DateOnly AsOfDate,
    decimal OpeningStock,
    decimal TotalPurchased,
    decimal TotalSold,
    decimal StockQuantity);

public record StockLedgerEntryDto(
    long Id,
    int ProductId,
    string ProductCode,
    string ProductName,
    DateOnly TransactionDate,
    VoucherKind VoucherKind,
    int VoucherId,
    string VoucherCode,
    StockMovementType MovementType,
    decimal QuantityChange,
    decimal UnitPrice,
    decimal BalanceAfter,
    string ActorId,
    string? Note,
    DateTime CreatedAt);

public class StockLedgerFilterRequest
{
    public int? ProductId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}
