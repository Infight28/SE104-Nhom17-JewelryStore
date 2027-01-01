using System.Text.Json.Serialization;

namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class ServiceOrderLineRequest
{
    public string ServiceTypeId { get; set; } = string.Empty;
    [JsonRequired] public decimal ExtraCost { get; set; }
    [JsonRequired] public int Quantity { get; set; } = 1;
    [JsonRequired] public decimal PrepaidAmount { get; set; }
    public DateOnly DeliveryDate { get; set; }
    public string? Note { get; set; }
    public string? ItemDescription { get; set; }
    public string? IntakeCondition { get; set; }
}

public sealed class CreateServiceOrderRequest
{
    public string VoucherCode { get; set; } = string.Empty;
    public string? InitialPaymentCode { get; set; }
    public DateOnly? VoucherDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    [JsonRequired] public string PaymentMethod { get; set; } = "Tiền mặt";
    public List<ServiceOrderLineRequest> Lines { get; set; } = [];
}

public sealed record ServiceStatusHistoryDto(long HistoryId, string EmployeeId, DateTime ChangedAt,
    string OldStatus, string NewStatus, string? Reason)
{
    public string? EmployeeName { get; init; }
}

public sealed record ServiceOrderLineDto(long LineId, int LineNumber, string ServiceTypeId, string ServiceTypeName,
    decimal BaseUnitPrice, decimal ExtraCost, int Quantity, decimal LineTotal, decimal PrepaidAmount,
    DateOnly DeliveryDate, string LineStatus, string? Note, string? ItemDescription, string? IntakeCondition,
    IReadOnlyList<ServiceStatusHistoryDto> History)
{
    public decimal CalculatedUnitPrice => BaseUnitPrice + ExtraCost;
    public decimal InitialRemainingAmount => LineTotal - PrepaidAmount;
}

public sealed record ServiceOrderDto(string VoucherId, DateTime CreatedAt, string CustomerName,
    string CustomerPhone, decimal AppliedPrepayRatio, string CreatorId, string CreatorName,
    decimal TotalAmount, decimal TotalPrepaid, decimal TotalCollected, string ProgressStatus,
    IReadOnlyList<ServiceOrderLineDto> Lines)
{
    public DateOnly VoucherDate => DateOnly.FromDateTime(CreatedAt);
    public decimal InitialRemainingAmount => TotalAmount - TotalPrepaid;
    public decimal TotalRemaining => TotalAmount - TotalCollected;
}

public sealed class ServiceOrderFilterRequest
{
    public string? Query { get; set; }
    public string? ProgressStatus { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class DeliverServiceLineRequest
{
    public DateOnly? ActionDate { get; set; }
    public string? Note { get; set; }
}

public sealed class RevertServiceLineRequest
{
    public DateOnly? ActionDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Note { get; set; }
}
