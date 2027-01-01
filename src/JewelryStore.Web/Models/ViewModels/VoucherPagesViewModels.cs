using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Transactions;

namespace JewelryStore.Web.Models.ViewModels;

public sealed class VoucherLineInput
{
    public string? ProductId { get; set; } = "";
    public string? Quantity { get; set; } = "1";
    public string? UnitPrice { get; set; } = "";
}

public sealed class VoucherInput
{
    public string? VoucherCode { get; set; } = "";
    public string? ReceiptDate { get; set; } = "";
    public string? SupplierId { get; set; } = "";
    public string? CustomerName { get; set; }
    public string? PaymentMethod { get; set; } = "Cash";
    public string? ReceivedAmount { get; set; } = "";
    public List<VoucherLineInput> Lines { get; set; } = [new()];
}

public sealed record VoucherEditorPage(string Kind, bool IsEdit, VoucherInput Input,
    IReadOnlyList<ProductDto> Products, IReadOnlyList<SupplierDto> Suppliers)
{
    public bool IsPurchase => Kind == "purchases";
}

public sealed record VoucherIndexPage(string Kind, string Query, string Status, string FromDate,
    string ToDate, string MinimumTotal, bool CanCreate, IReadOnlyList<PurchaseReceiptDto> Purchases,
    IReadOnlyList<SaleReceiptDto> Sales)
{
    public string SupplierId { get; init; } = "";
    public string PaymentMethod { get; init; } = "";
    public bool HideCost { get; init; }
    public bool IsPurchase => Kind == "purchases";
}

public sealed record VoucherDetailPage(string Kind, PurchaseReceiptDto? Purchase, SaleReceiptDto? Sale,
    IReadOnlyDictionary<string, ProductDto> Products, SupplierDto? Supplier, bool CanEdit, bool CanApprove)
{
    public bool IsPurchase => Kind == "purchases";
    public string Code => Purchase?.VoucherCode ?? Sale!.VoucherCode;
    public string? ProcessedByName { get; init; }
    public string? SaleCreatedByName { get; init; }
    public bool PendingBlockedByClosedPeriod { get; init; }
    public bool HideCost { get; init; }
}
