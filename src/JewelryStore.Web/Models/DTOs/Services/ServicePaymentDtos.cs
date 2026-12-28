using System.Text.Json.Serialization;

namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class CollectServicePaymentRequest
{
    public string PaymentCode { get; set; } = string.Empty;
    public string ServiceVoucherId { get; set; } = string.Empty;
    public DateOnly? PaymentDate { get; set; }
    [JsonRequired] public decimal Amount { get; set; }
    [JsonRequired] public string PaymentMethod { get; set; } = "Tiền mặt";
    public string? Note { get; set; }
}

public sealed record ServicePaymentDto(string PaymentId, string ServiceVoucherId, DateTime CollectedAt,
    decimal Amount, string PaymentKind, string PaymentMethod, string CollectorId, string CollectorName, string? Note)
{
    public DateOnly PaymentDate => DateOnly.FromDateTime(CollectedAt);
}
