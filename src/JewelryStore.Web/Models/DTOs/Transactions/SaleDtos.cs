using System.ComponentModel.DataAnnotations;
using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Transactions;

public sealed class SaleReceiptLineRequest
{
    [Required, MaxLength(20)]
    public string ProductId { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}

public sealed class CreateSaleReceiptRequest
{
    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;
    public DateOnly? ReceiptDate { get; set; }
    [MaxLength(100)]
    public string? CustomerName { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public decimal ReceivedAmount { get; set; }
    public List<SaleReceiptLineRequest> Lines { get; set; } = new();
}

public sealed class SaleFilterRequest
{
    public string? Keyword { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public decimal? MinTotal { get; set; }
}

public record SaleReceiptLineDto(int LineNumber, string ProductCode, string ProductName,
    decimal Quantity, decimal UnitPrice, decimal LineTotal);

public record SaleReceiptDto(string VoucherCode, DateTime CreatedAt, string? CustomerName,
    string CreatedBy, PaymentMethod PaymentMethod, decimal TotalAmount, decimal ReceivedAmount,
    decimal ChangeAmount, IReadOnlyList<SaleReceiptLineDto> Lines);
