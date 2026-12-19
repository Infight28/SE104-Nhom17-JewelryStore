using System.Text.RegularExpressions;

namespace JewelryStore.Web.Models.DTOs.Services;

public static class BackendRoles
{
    public const string Manager = "QuanLy";
    public const string SalesStaff = "NhanVienBanHang";
    public const string WarehouseStaff = "NhanVienKho";
}

public static class BackendPermissionKeys
{
    public const string ServiceCreate = "service_create";
    public const string StocktakeCreate = "stocktake_create";
    public const string VoucherApprove = "voucher_approve";
    public const string PeriodClose = "period_close";
    public const string ReportView = "report_view";
}

public static class VoucherApprovalStatuses
{
    public const string Pending = "Chờ duyệt";
    public const string Approved = "Đã duyệt";
    public const string Rejected = "Từ chối";
    public const string Cancelled = "Đã hủy";
}

public static class ServiceProgressStatuses
{
    public const string InProgress = "Chưa hoàn thành";
    public const string Completed = "Hoàn thành";
}

public static class ServiceLineStatuses
{
    public const string NotDelivered = "Chưa giao";
    public const string Delivered = "Đã giao";
}

public static class PaymentKinds
{
    public const string Prepayment = "Thu trả trước";
    public const string Additional = "Thu bổ sung";
    public const string Remaining = "Thu phần còn lại";
}

public static class PaymentMethods
{
    public const string Cash = "Tiền mặt";
    public const string BankTransfer = "Chuyển khoản";

    public static bool IsValid(string? method) =>
        string.Equals(method, Cash, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(method, BankTransfer, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string method) =>
        string.Equals(method.Trim(), BankTransfer, StringComparison.OrdinalIgnoreCase)
            ? BankTransfer
            : Cash;
}

public static class AccountingPeriodStatuses
{
    public const string Open = "Mở";
    public const string Closed = "Đã chốt";
    public const string Locked = "Đã khóa";
}

public sealed record ActorContext(
    string EmployeeId,
    string FullName,
    string Role,
    IReadOnlySet<string> Permissions)
{
    public bool IsManager => string.Equals(Role, BackendRoles.Manager, StringComparison.OrdinalIgnoreCase);

    public bool HasPermission(string permissionKey)
    {
        // Quy tắc cứng theo ROLE_MATRIX & Prototype: Quản lý không được tự lập/sửa/hủy phiếu
        if (IsManager && (permissionKey == BackendPermissionKeys.ServiceCreate ||
                          permissionKey == BackendPermissionKeys.StocktakeCreate))
        {
            return false;
        }

        return Permissions.Contains(permissionKey);
    }
}

public sealed record ServiceOperationResult(bool Ok, string Message, string? ResourceId = null)
{
    public static ServiceOperationResult Success(string message, string? resourceId = null) =>
        new(true, message, resourceId);

    public static ServiceOperationResult Fail(string message) =>
        new(false, message);
}

public sealed record ServiceOperationResult<T>(bool Ok, string Message, T? Data = default, string? ResourceId = null)
{
    public static ServiceOperationResult<T> Success(T data, string message = "Thành công.", string? resourceId = null) =>
        new(true, message, data, resourceId);

    public static ServiceOperationResult<T> Fail(string message) =>
        new(false, message, default);
}

public static partial class PhoneNumberNormalizer
{
    [GeneratedRegex(@"[\s\.\-\(\)]")]
    private static partial Regex SeparatorRegex();

    [GeneratedRegex(@"^0[35789]\d{8}$")]
    private static partial Regex VietnamMobileRegex();

    public static bool TryNormalize(string? rawPhone, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(rawPhone))
        {
            return false;
        }

        var cleaned = SeparatorRegex().Replace(rawPhone.Trim(), string.Empty);
        if (cleaned.StartsWith("+84", StringComparison.Ordinal))
        {
            cleaned = "0" + cleaned[3..];
        }
        else if (cleaned.StartsWith("84", StringComparison.Ordinal) && cleaned.Length == 11)
        {
            cleaned = "0" + cleaned[2..];
        }

        if (!VietnamMobileRegex().IsMatch(cleaned))
        {
            return false;
        }

        normalized = cleaned;
        return true;
    }
}
