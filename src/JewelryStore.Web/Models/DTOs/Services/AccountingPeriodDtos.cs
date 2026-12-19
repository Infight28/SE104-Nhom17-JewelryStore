namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class ChangePeriodStatusRequest
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string TargetStatus { get; set; } = AccountingPeriodStatuses.Closed;
    public string? Reason { get; set; }
}

public sealed class AccountingPeriodDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string Status { get; set; } = AccountingPeriodStatuses.Open;
    public string? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? Reason { get; set; }
}
