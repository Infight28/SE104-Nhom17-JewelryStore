using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.DTOs.Transactions;

public sealed class PurchaseFilterRequest
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? Status { get; set; }
    public string? SupplierId { get; set; }
    public string? Keyword { get; set; }
    public decimal? MinTotal { get; set; }
}

public sealed class CreatePurchaseReceiptRequest
{
    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;

    public DateOnly? ReceiptDate { get; set; }

    [Required, MaxLength(20)]
    public string SupplierId { get; set; } = string.Empty;

    [Required, MinLength(1)]
    public List<PurchaseReceiptLineRequest> Lines { get; set; } = [];
}

public sealed class UpdatePurchaseReceiptRequest
{
    [Required, MaxLength(20)]
    public string SupplierId { get; set; } = string.Empty;

    [Required, MinLength(1)]
    public List<PurchaseReceiptLineRequest> Lines { get; set; } = [];
}

public sealed class PurchaseReceiptLineRequest
{
    [Required, MaxLength(20)]
    public string ProductId { get; set; } = string.Empty;

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class RejectPurchaseRequest
{
    [Required, MaxLength(255)]
    public string Reason { get; set; } = string.Empty;
}

public sealed record PurchaseReceiptLineDto(
    int LineNumber,
    string ProductId,
    string ProductName,
    string UnitName,
    bool AllowDecimal,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record PurchaseReceiptDto(
    string VoucherCode,
    DateTime ReceiptDate,
    string Status,
    string SupplierId,
    string SupplierName,
    string? SupplierPhone,
    string CreatedBy,
    string CreatedByName,
    string? ProcessedBy,
    DateTime? ProcessedAt,
    string? RejectReason,
    decimal TotalAmount,
    IReadOnlyList<PurchaseReceiptLineDto> Lines);
