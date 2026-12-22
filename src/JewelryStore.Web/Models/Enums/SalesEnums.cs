namespace JewelryStore.Web.Models.Enums;

public enum VoucherStatus { PendingApproval = 1, Approved = 2, Rejected = 3 }
public enum PaymentMethod { Cash = 1, BankTransfer = 2 }
public enum AccountingPeriodStatus { Open = 0, Closed = 1, Locked = 2 }
public enum UserRole { Unknown = 0, Manager = 1, SalesStaff = 2, WarehouseStaff = 3 }

public static class EnumDisplayExtensions
{
    public static string ToVietnameseLabel(this VoucherStatus status) => status switch
    {
        VoucherStatus.PendingApproval => "Chờ duyệt",
        VoucherStatus.Approved => "Đã duyệt",
        VoucherStatus.Rejected => "Từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
    public static string ToVietnameseLabel(this PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Tiền mặt",
        PaymentMethod.BankTransfer => "Chuyển khoản",
        _ => throw new ArgumentOutOfRangeException(nameof(method))
    };
    public static string ToVietnameseLabel(this AccountingPeriodStatus status) => status switch
    {
        AccountingPeriodStatus.Open => "Mở",
        AccountingPeriodStatus.Closed => "Đã chốt",
        AccountingPeriodStatus.Locked => "Đã khóa",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}
