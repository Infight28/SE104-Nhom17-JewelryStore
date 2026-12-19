namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class CollectServicePaymentRequest
{
    public string ServiceVoucherId { get; set; } = string.Empty;
    public int? ServiceLineId { get; set; }
    public DateOnly PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = PaymentMethods.Cash;
    public string? Note { get; set; }
}

public sealed class ServicePaymentDto
{
    public string PaymentId { get; set; } = string.Empty;
    public string ServiceVoucherId { get; set; } = string.Empty;
    public int? ServiceLineId { get; set; }
    public DateOnly PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public string PaymentKind { get; set; } = PaymentKinds.Prepayment;
    public string PaymentMethod { get; set; } = PaymentMethods.Cash;
    public string CollectorId { get; set; } = string.Empty;
    public string CollectorName { get; set; } = string.Empty;
    public string? Note { get; set; }
    public bool IsCancelled { get; set; }
}
