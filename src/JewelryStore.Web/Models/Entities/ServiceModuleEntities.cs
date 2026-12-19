using System.ComponentModel.DataAnnotations;
using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.Entities;

// Bảng của module Dịch vụ, Thu tiền, Kiểm kê & Khóa kỳ (hợp đồng: docs/backend/Cấu trúc phiếu dịch vụ, phiếu thu và kiểm kê.md).
// Trạng thái lưu đúng nhãn tiếng Việt của hợp đồng (VoucherApprovalStatuses, ServiceLineStatuses, ...), có CHECK constraint.

public class ServiceType
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public decimal BaseUnitPrice { get; set; }

    public bool IsActive { get; set; } = true;
}

public class ServiceOrder
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;

    public DateOnly VoucherDate { get; set; }

    [Required, MaxLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, MaxLength(15)]
    public string CustomerPhone { get; set; } = string.Empty;

    public decimal MinPrepayPercent { get; set; }

    [Required, MaxLength(20)]
    public string ApprovalStatus { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string ProgressStatus { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string CreatorId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CreatorName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? ApproverId { get; set; }

    [MaxLength(120)]
    public string? ApproverName { get; set; }

    public DateTime? ApprovedAt { get; set; }

    [MaxLength(500)]
    public string? NoteReason { get; set; }

    public ICollection<ServiceOrderLine> Lines { get; set; } = new List<ServiceOrderLine>();

    public ICollection<ServicePayment> Payments { get; set; } = new List<ServicePayment>();
}

public class ServiceOrderLine
{
    public int Id { get; set; }

    public int ServiceOrderId { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;

    /// <summary>Số thứ tự dòng trong phiếu (LineId của DTO), duy nhất theo phiếu.</summary>
    public int LineNo { get; set; }

    public int ServiceTypeId { get; set; }

    public ServiceType ServiceType { get; set; } = null!;

    [Required, MaxLength(150)]
    public string ServiceTypeNameSnapshot { get; set; } = string.Empty;

    public decimal BaseUnitPrice { get; set; }

    public decimal ExtraCost { get; set; }

    public int Quantity { get; set; }

    public decimal PrepaidAmount { get; set; }

    public decimal CollectedAmount { get; set; }

    public DateOnly DeliveryDate { get; set; }

    [Required, MaxLength(20)]
    public string LineStatus { get; set; } = string.Empty;

    public DateTime? DeliveredAt { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    [MaxLength(500)]
    public string? StatusRevertReason { get; set; }
}

public class ServicePayment
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string PaymentCode { get; set; } = string.Empty;

    public int ServiceOrderId { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;

    /// <summary>Null khi thu theo tổng phiếu (ví dụ thu trả trước lúc lập phiếu).</summary>
    public int? ServiceOrderLineId { get; set; }

    public ServiceOrderLine? ServiceOrderLine { get; set; }

    public DateOnly PaymentDate { get; set; }

    public decimal Amount { get; set; }

    [Required, MaxLength(30)]
    public string PaymentKind { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string PaymentMethod { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string CollectorId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CollectorName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Note { get; set; }

    public bool IsCancelled { get; set; }
}

public class Stocktake
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;

    public DateOnly StocktakeDate { get; set; }

    [Required, MaxLength(50)]
    public string CreatorId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CreatorName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Note { get; set; }

    [Required, MaxLength(20)]
    public string ApprovalStatus { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? ApproverId { get; set; }

    [MaxLength(120)]
    public string? ApproverName { get; set; }

    public DateTime? ApprovedAt { get; set; }

    [MaxLength(500)]
    public string? RejectReason { get; set; }

    public ICollection<StocktakeLine> Lines { get; set; } = new List<StocktakeLine>();
}

public class StocktakeLine
{
    public int Id { get; set; }

    public int StocktakeId { get; set; }

    public Stocktake Stocktake { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Required, MaxLength(20)]
    public string ProductCodeSnapshot { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string ProductNameSnapshot { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? CategoryNameSnapshot { get; set; }

    [Required, MaxLength(50)]
    public string UnitNameSnapshot { get; set; } = string.Empty;

    public bool AllowDecimalSnapshot { get; set; }

    public decimal SystemQuantity { get; set; }

    public decimal ActualQuantity { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

/// <summary>
/// Nhật ký chốt/khóa/mở kỳ (lý do bắt buộc khi mở lại kỳ đã khóa).
/// Tách bảng riêng để không đổi cấu trúc bảng AccountingPeriods dùng chung với module Mua/Bán.
/// </summary>
public class AccountingPeriodLog
{
    public long Id { get; set; }

    [Required, MaxLength(7)]
    public string YearMonth { get; set; } = string.Empty;

    public AccountingPeriodStatus FromStatus { get; set; }

    public AccountingPeriodStatus ToStatus { get; set; }

    [Required, MaxLength(50)]
    public string ActorId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string ActorName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
