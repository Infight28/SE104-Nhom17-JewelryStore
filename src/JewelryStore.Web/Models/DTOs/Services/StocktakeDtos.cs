namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class StocktakeLineRequest
{
    public string ProductId { get; set; } = string.Empty;
    public decimal ActualQuantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class CreateStocktakeRequest
{
    public DateOnly StocktakeDate { get; set; }
    public string? Note { get; set; }
    public List<StocktakeLineRequest> Lines { get; set; } = [];
}

public sealed class StocktakeLineDto
{
    public string ProductId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public bool AllowDecimal { get; set; }
    public decimal SystemQuantity { get; set; }
    public decimal ActualQuantity { get; set; }
    public decimal Difference => Math.Round(ActualQuantity - SystemQuantity, 3, MidpointRounding.AwayFromZero);
    public string Reason { get; set; } = string.Empty;
}

public sealed class StocktakeDto
{
    public string VoucherId { get; set; } = string.Empty;
    public DateOnly StocktakeDate { get; set; }
    public string CreatorId { get; set; } = string.Empty;
    public string CreatorName { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string ApprovalStatus { get; set; } = VoucherApprovalStatuses.Pending;
    public string? ApproverId { get; set; }
    public string? ApproverName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? RejectReason { get; set; }
    public List<StocktakeLineDto> Lines { get; set; } = [];
    public int TotalItems => Lines.Count;
    public int DiffCount => Lines.Count(l => l.Difference != 0m);
}

public sealed class StocktakeFilterRequest
{
    public string? Query { get; set; }
    public string? ApprovalStatus { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}

public sealed class StockAsOfDto
{
    public string ProductId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public bool AllowDecimal { get; set; }
    public decimal SystemQuantity { get; set; }
}
