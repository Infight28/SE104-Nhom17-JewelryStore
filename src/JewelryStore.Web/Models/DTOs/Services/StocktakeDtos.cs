using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class StocktakeLineRequest
{
    [Required, MaxLength(20)] public string ProductId { get; set; } = string.Empty;
    [JsonRequired] public decimal ActualQuantity { get; set; }
    public string? Reason { get; set; }
}

public sealed class CreateStocktakeRequest
{
    [Required, MaxLength(20)] public string VoucherCode { get; set; } = string.Empty;
    public DateOnly? StocktakeDate { get; set; }
    public string? Note { get; set; }
    public List<StocktakeLineRequest> Lines { get; set; } = [];
}

public sealed class UpdateStocktakeRequest
{
    public string? Note { get; set; }
    public List<StocktakeLineRequest> Lines { get; set; } = [];
}

public sealed class RejectStocktakeRequest
{
    public string? Reason { get; set; }
}

public sealed class StocktakeFilterRequest
{
    public string? Query { get; set; }
    public string? ConfirmationStatus { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public record StocktakeLineDto(long LineId, string ProductId, string ProductName,
    string UnitName, bool AllowDecimal, decimal SystemQuantity, decimal ActualQuantity,
    decimal Difference, string? Reason);

public record StocktakeDto(string VoucherCode, DateTime StocktakeAt, string CreatorId,
    string CreatorName, string ConfirmationStatus, string? ConfirmedBy, DateTime? ConfirmedAt,
    string? Note, IReadOnlyList<StocktakeLineDto> Lines)
{
    public string? ConfirmedByName { get; init; }
    public string? RejectionReason { get; init; }
}

/// <summary>Chênh lệch ở lần kiểm kê đã xác nhận gần nhất của một sản phẩm.</summary>
public record PreviousDifferenceDto(string ProductId, string VoucherCode, DateTime StocktakeAt,
    decimal Difference, string? Reason);
