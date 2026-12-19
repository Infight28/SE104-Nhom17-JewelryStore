using System.ComponentModel.DataAnnotations;
using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.Entities;

public class PurchaseReceipt
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;

    public DateOnly ReceiptDate { get; set; }

    public int SupplierId { get; set; }

    public Supplier Supplier { get; set; } = null!;

    [MaxLength(500)]
    public string? Note { get; set; }

    public VoucherStatus Status { get; set; } = VoucherStatus.PendingApproval;

    public decimal TotalAmount { get; set; }

    [Required, MaxLength(50)]
    public string CreatedBy { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CreatedByName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(50)]
    public string? UpdatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    [MaxLength(50)]
    public string? ApprovedBy { get; set; }

    [MaxLength(120)]
    public string? ApprovedByName { get; set; }

    public DateTime? ApprovedAt { get; set; }

    [MaxLength(500)]
    public string? RejectReason { get; set; }

    [MaxLength(50)]
    public string? CancelledBy { get; set; }

    [MaxLength(120)]
    public string? CancelledByName { get; set; }

    public DateTime? CancelledAt { get; set; }

    [MaxLength(500)]
    public string? CancelReason { get; set; }

    public ICollection<PurchaseReceiptLine> Lines { get; set; } = new List<PurchaseReceiptLine>();
}

public class PurchaseReceiptLine
{
    public int Id { get; set; }

    public int PurchaseReceiptId { get; set; }

    public PurchaseReceipt PurchaseReceipt { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Required, MaxLength(20)]
    public string ProductCodeSnapshot { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string ProductNameSnapshot { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string ProductTypeNameSnapshot { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string UnitNameSnapshot { get; set; } = string.Empty;

    public bool AllowDecimalSnapshot { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}

public class SaleReceipt
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;

    public DateOnly ReceiptDate { get; set; }

    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    [Required, MaxLength(150)]
    public string CustomerNameSnapshot { get; set; } = "Khách lẻ";

    [MaxLength(20)]
    public string? CustomerPhoneSnapshot { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public decimal TotalAmount { get; set; }

    public decimal ReceivedAmount { get; set; }

    public decimal ChangeAmount { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public VoucherStatus Status { get; set; } = VoucherStatus.PendingApproval;

    [Required, MaxLength(50)]
    public string CreatedBy { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CreatedByName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(50)]
    public string? UpdatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    [MaxLength(50)]
    public string? ApprovedBy { get; set; }

    [MaxLength(120)]
    public string? ApprovedByName { get; set; }

    public DateTime? ApprovedAt { get; set; }

    [MaxLength(500)]
    public string? RejectReason { get; set; }

    [MaxLength(50)]
    public string? CancelledBy { get; set; }

    [MaxLength(120)]
    public string? CancelledByName { get; set; }

    public DateTime? CancelledAt { get; set; }

    [MaxLength(500)]
    public string? CancelReason { get; set; }

    public ICollection<SaleReceiptLine> Lines { get; set; } = new List<SaleReceiptLine>();
}

public class SaleReceiptLine
{
    public int Id { get; set; }

    public int SaleReceiptId { get; set; }

    public SaleReceipt SaleReceipt { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Required, MaxLength(20)]
    public string ProductCodeSnapshot { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string ProductNameSnapshot { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string ProductTypeNameSnapshot { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string UnitNameSnapshot { get; set; } = string.Empty;

    public bool AllowDecimalSnapshot { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}

public class StockLedgerEntry
{
    public long Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public DateOnly TransactionDate { get; set; }

    public VoucherKind VoucherKind { get; set; }

    public int VoucherId { get; set; }

    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;

    public StockMovementType MovementType { get; set; }

    public decimal QuantityChange { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal BalanceAfter { get; set; }

    [Required, MaxLength(50)]
    public string ActorId { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AccountingPeriod
{
    public int Id { get; set; }

    /// <summary>
    /// Định dạng yyyy-MM (ví dụ: 2026-12).
    /// </summary>
    [Required, MaxLength(7)]
    public string YearMonth { get; set; } = string.Empty;

    public AccountingPeriodStatus Status { get; set; } = AccountingPeriodStatus.Open;

    [MaxLength(50)]
    public string? UpdatedBy { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class VoucherApprovalLog
{
    public long Id { get; set; }

    public VoucherKind VoucherKind { get; set; }

    public int VoucherId { get; set; }

    [Required, MaxLength(20)]
    public string VoucherCode { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Action { get; set; } = string.Empty;

    public VoucherStatus? FromStatus { get; set; }

    public VoucherStatus ToStatus { get; set; }

    [Required, MaxLength(50)]
    public string ActorId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string ActorName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
