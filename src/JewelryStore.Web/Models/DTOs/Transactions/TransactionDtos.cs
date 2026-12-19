using System.ComponentModel.DataAnnotations;
using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Transactions;

// ===== PHIẾU MUA HÀNG =====
public record PurchaseReceiptLineDto(
    int Id,
    int ProductId,
    string ProductCode,
    string ProductName,
    string ProductTypeName,
    string UnitName,
    bool AllowDecimal,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record PurchaseReceiptDto(
    int Id,
    string VoucherCode,
    DateOnly ReceiptDate,
    int SupplierId,
    string SupplierCode,
    string SupplierName,
    string SupplierPhone,
    string? Note,
    VoucherStatus Status,
    string StatusLabel,
    decimal TotalAmount,
    string CreatedBy,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    string? ApprovedBy,
    string? ApprovedByName,
    DateTime? ApprovedAt,
    string? RejectReason,
    string? CancelledBy,
    string? CancelledByName,
    DateTime? CancelledAt,
    string? CancelReason,
    IReadOnlyList<PurchaseReceiptLineDto> Lines);

public class PurchaseReceiptLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Sản phẩm là bắt buộc.")]
    public int ProductId { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}

public class CreatePurchaseReceiptRequest
{
    [Required]
    public DateOnly ReceiptDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Nhà cung cấp là bắt buộc.")]
    public int SupplierId { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>
    /// True = lưu và gửi duyệt ngay (PendingApproval, tác động tăng tồn kho ngay);
    /// False = lưu Nháp (Draft, chưa tác động tồn kho).
    /// </summary>
    public bool SubmitForApproval { get; set; } = true;

    public List<PurchaseReceiptLineRequest> Lines { get; set; } = new();
}

public class UpdatePurchaseReceiptRequest
{
    [Required]
    public DateOnly ReceiptDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Nhà cung cấp là bắt buộc.")]
    public int SupplierId { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public List<PurchaseReceiptLineRequest> Lines { get; set; } = new();
}

public class PurchaseFilterRequest
{
    public string? Keyword { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public VoucherStatus? Status { get; set; }
    public int? SupplierId { get; set; }
    public decimal? MinTotal { get; set; }
}

// ===== PHIẾU BÁN HÀNG =====
public record SaleReceiptLineDto(
    int Id,
    int ProductId,
    string ProductCode,
    string ProductName,
    string ProductTypeName,
    string UnitName,
    bool AllowDecimal,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record SaleReceiptDto(
    int Id,
    string VoucherCode,
    DateOnly ReceiptDate,
    int? CustomerId,
    string? CustomerCode,
    string CustomerName,
    string? CustomerPhone,
    PaymentMethod PaymentMethod,
    string PaymentMethodLabel,
    decimal TotalAmount,
    decimal ReceivedAmount,
    decimal ChangeAmount,
    string? Note,
    VoucherStatus Status,
    string StatusLabel,
    string CreatedBy,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime? SubmittedAt,
    string? ApprovedBy,
    string? ApprovedByName,
    DateTime? ApprovedAt,
    string? RejectReason,
    string? CancelledBy,
    string? CancelledByName,
    DateTime? CancelledAt,
    string? CancelReason,
    IReadOnlyList<SaleReceiptLineDto> Lines);

public class SaleReceiptLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Sản phẩm là bắt buộc.")]
    public int ProductId { get; set; }

    public decimal Quantity { get; set; }
}

public class CreateSaleReceiptRequest
{
    [Required]
    public DateOnly ReceiptDate { get; set; }

    public int? CustomerId { get; set; }

    [MaxLength(150)]
    public string? CustomerName { get; set; }

    [MaxLength(20)]
    public string? CustomerPhone { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public decimal ReceivedAmount { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>
    /// True = lưu và gửi duyệt ngay (PendingApproval, trừ tồn kho ngay);
    /// False = lưu Nháp (Draft, chưa trừ tồn kho).
    /// </summary>
    public bool SubmitForApproval { get; set; } = true;

    public List<SaleReceiptLineRequest> Lines { get; set; } = new();
}

public class UpdateSaleReceiptRequest
{
    [Required]
    public DateOnly ReceiptDate { get; set; }

    public int? CustomerId { get; set; }

    [MaxLength(150)]
    public string? CustomerName { get; set; }

    [MaxLength(20)]
    public string? CustomerPhone { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public decimal ReceivedAmount { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public List<SaleReceiptLineRequest> Lines { get; set; } = new();
}

public class SaleFilterRequest
{
    public string? Keyword { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public VoucherStatus? Status { get; set; }
    public int? CustomerId { get; set; }
    public decimal? MinTotal { get; set; }
}

// ===== DUYỆT / TỪ CHỐI / HỦY CHỨNG TỪ =====
public class CancelVoucherRequest
{
    [Required(ErrorMessage = "Lý do hủy phiếu là bắt buộc.")]
    [MinLength(4, ErrorMessage = "Lý do hủy phiếu phải có ít nhất 4 ký tự.")]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class RejectVoucherRequest
{
    [Required(ErrorMessage = "Lý do từ chối là bắt buộc.")]
    [MinLength(4, ErrorMessage = "Lý do từ chối phải có ít nhất 4 ký tự.")]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public record ApprovalQueueItemDto(
    VoucherKind VoucherKind,
    string KindLabel,
    int VoucherId,
    string VoucherCode,
    DateOnly ReceiptDate,
    string CreatedBy,
    string CreatedByName,
    string CounterpartyName,
    int LineCount,
    decimal TotalAmount,
    VoucherStatus Status,
    string StatusLabel,
    string? ApprovedByName,
    DateTime? ApprovedAt,
    string? RejectReason,
    string? CancelReason);

public class ApprovalQueueFilterRequest
{
    public VoucherKind? VoucherKind { get; set; }
    public VoucherStatus? Status { get; set; }
}

public record VoucherApprovalLogDto(
    long Id,
    VoucherKind VoucherKind,
    int VoucherId,
    string VoucherCode,
    string Action,
    string? FromStatus,
    string ToStatus,
    string ActorId,
    string ActorName,
    string? Reason,
    DateTime CreatedAt);
