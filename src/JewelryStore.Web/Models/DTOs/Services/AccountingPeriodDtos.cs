using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class ChangePeriodStatusRequest
{
    public int Year { get; set; }
    public int Month { get; set; }
    [Required] public string TargetStatus { get; set; } = string.Empty;
    [MaxLength(255)] public string? Reason { get; set; }
}

public record AccountingPeriodDto(long? PeriodId, int Year, int Month, string Status,
    string? ClosedBy, DateTime? ClosedAt, DateTime? LockedAt, string? Note);
