namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class ServiceOrderLineRequest
{
    public string ServiceTypeId { get; set; } = string.Empty;
    public decimal ExtraCost { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal PrepaidAmount { get; set; }
    public DateOnly DeliveryDate { get; set; }
    public string? Note { get; set; }
}

public sealed class CreateServiceOrderRequest
{
    public DateOnly VoucherDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = PaymentMethods.Cash;
    public List<ServiceOrderLineRequest> Lines { get; set; } = [];
}

public sealed class UpdateServiceOrderRequest
{
    public string VoucherId { get; set; } = string.Empty;
    public DateOnly VoucherDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = PaymentMethods.Cash;
    public List<ServiceOrderLineRequest> Lines { get; set; } = [];
}

public sealed class ServiceOrderLineDto
{
    public int LineId { get; set; }
    public string ServiceTypeId { get; set; } = string.Empty;
    public string ServiceTypeName { get; set; } = string.Empty;
    public decimal BaseUnitPrice { get; set; }
    public decimal ExtraCost { get; set; }
    public decimal CalculatedUnitPrice => BaseUnitPrice + ExtraCost;
    public int Quantity { get; set; }
    public decimal LineTotal => CalculatedUnitPrice * Quantity;
    public decimal PrepaidAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal RemainingAmount => Math.Max(0m, LineTotal - CollectedAmount);
    public DateOnly DeliveryDate { get; set; }
    public string LineStatus { get; set; } = ServiceLineStatuses.NotDelivered;
    public DateTime? DeliveredAt { get; set; }
    public string? Note { get; set; }
    public string? StatusRevertReason { get; set; }
}

public sealed class ServiceOrderDto
{
    public string VoucherId { get; set; } = string.Empty;
    public DateOnly VoucherDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public decimal MinPrepayPercent { get; set; } = 50m;
    public decimal TotalAmount => Lines.Sum(l => l.LineTotal);
    public decimal TotalPrepaid => Lines.Sum(l => l.PrepaidAmount);
    public decimal TotalCollected => Lines.Sum(l => l.CollectedAmount);
    public decimal TotalRemaining => Math.Max(0m, TotalAmount - TotalCollected);
    public string ApprovalStatus { get; set; } = VoucherApprovalStatuses.Pending;
    public string ProgressStatus { get; set; } = ServiceProgressStatuses.InProgress;
    public string CreatorId { get; set; } = string.Empty;
    public string CreatorName { get; set; } = string.Empty;
    public string? ApproverId { get; set; }
    public string? ApproverName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? NoteReason { get; set; }
    public List<ServiceOrderLineDto> Lines { get; set; } = [];
}

public sealed class ServiceOrderFilterRequest
{
    public string? Query { get; set; }
    public string? ApprovalStatus { get; set; }
    public string? ProgressStatus { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class DeliverServiceLineRequest
{
    public string VoucherId { get; set; } = string.Empty;
    public int LineId { get; set; }
    public DateOnly ActionDate { get; set; }
}

public sealed class RevertServiceLineRequest
{
    public string VoucherId { get; set; } = string.Empty;
    public int LineId { get; set; }
    public DateOnly ActionDate { get; set; }
    public string Reason { get; set; } = string.Empty;
}
