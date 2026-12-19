namespace JewelryStore.Web.Models.Enums;

/// <summary>
/// Trạng thái vòng đời chứng từ (Phiếu mua / Phiếu bán).
/// - Draft: Nháp, chưa tác động tồn kho và chưa tính doanh thu.
/// - PendingApproval: Đã gửi duyệt, đã tác động tồn kho (nhập/xuất tạm giữ), chưa tính doanh thu.
/// - Approved: Quản lý đã duyệt, chốt tồn kho và tính vào doanh thu chính thức.
/// - Rejected: Quản lý từ chối (bắt buộc lý do), hoàn tồn kho, không tính doanh thu.
/// - Cancelled: Người lập hủy trước khi duyệt (bắt buộc lý do), hoàn tồn kho, không tính doanh thu.
/// </summary>
public enum VoucherStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public enum VoucherKind
{
    Purchase = 1,
    Sale = 2
}

public enum PaymentMethod
{
    Cash = 1,
    BankTransfer = 2
}

public enum StockMovementType
{
    PurchaseIn = 1,
    SaleOut = 2,
    PurchaseEditAdjustment = 3,
    SaleEditAdjustment = 4,
    PurchaseReversal = 5,
    SaleReversal = 6
}

public enum AccountingPeriodStatus
{
    Open = 0,
    Closed = 1,
    Locked = 2
}

public enum UserRole
{
    Manager = 1,
    SalesStaff = 2,
    WarehouseStaff = 3
}

public static class EnumDisplayExtensions
{
    public static string ToVietnameseLabel(this VoucherStatus status) => status switch
    {
        VoucherStatus.Draft => "Nháp",
        VoucherStatus.PendingApproval => "Chờ duyệt",
        VoucherStatus.Approved => "Đã duyệt",
        VoucherStatus.Rejected => "Từ chối",
        VoucherStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };

    public static string ToVietnameseLabel(this PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Tiền mặt",
        PaymentMethod.BankTransfer => "Chuyển khoản",
        _ => method.ToString()
    };

    public static string ToVietnameseLabel(this AccountingPeriodStatus status) => status switch
    {
        AccountingPeriodStatus.Open => "Mở",
        AccountingPeriodStatus.Closed => "Đã chốt",
        AccountingPeriodStatus.Locked => "Đã khóa",
        _ => status.ToString()
    };

    public static bool AffectsStock(this VoucherStatus status) =>
        status is VoucherStatus.PendingApproval or VoucherStatus.Approved;
}
