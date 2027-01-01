using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using JewelryStore.Web.Models.DTOs.Auth;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Services.Auth;

public static class EmployeeAccountRules
{
    public const string InactiveStatus = "Đã nghỉ việc";

    public static bool IsEmployeeRole(string? role) => role is AuthConstants.Sales or AuthConstants.Warehouse;
    public static bool IsValidStatus(string? status) => status is AuthConstants.ActiveStatus or InactiveStatus;
    public static bool CanHoldRevertRight(string? role, string? status) =>
        role == AuthConstants.Sales && status == AuthConstants.ActiveStatus;
    public static bool IsValidPassword(string? password) => !string.IsNullOrWhiteSpace(password) && password.Length is >= 6 and <= 128;
    public static bool IsValidIdentifier(string? value, int maxLength) => !string.IsNullOrWhiteSpace(value)
        && value.Length <= maxLength && Regex.IsMatch(value, @"\A[A-Za-z0-9_.-]+\z");

    // Shared by MVC input validation and the service, including callers outside MVC.
    public static IReadOnlyList<AccountAdminFieldError> Validate(CreateEmployeeAccountRequest request)
    {
        var errors = ValidateCommon(request.FullName, request.Username);
        if (!IsEmployeeRole(request.Role))
            errors.Add(new(nameof(request.Role), "Chỉ được cấp vai trò nhân viên bán hàng hoặc nhân viên kho."));
        ValidateRights(request.Rights, errors);
        if (!IsValidIdentifier(request.EmployeeId, 20))
            errors.Add(new(nameof(request.EmployeeId), "Mã nhân viên không hợp lệ."));
        if (!IsValidPassword(request.Password))
            errors.Add(new(nameof(request.Password), "Mật khẩu phải có từ 6 đến 128 ký tự và không được chỉ chứa khoảng trắng."));
        return errors;
    }

    public static IReadOnlyList<AccountAdminFieldError> Validate(EditEmployeeAccountRequest request)
    {
        var errors = ValidateCommon(request.FullName, request.Username);
        if (!IsEmployeeRole(request.Role))
            errors.Add(new(nameof(request.Role), "Chỉ được chọn vai trò nhân viên bán hàng hoặc nhân viên kho."));
        ValidateRights(request.Rights, errors);
        if (!IsValidStatus(request.Status))
            errors.Add(new(nameof(request.Status), "Tình trạng tài khoản không hợp lệ."));
        if (string.IsNullOrWhiteSpace(request.Version))
            errors.Add(new(nameof(request.Version), "Vui lòng mở lại trang sửa tài khoản."));
        else if (request.Version.Length != 64)
            errors.Add(new(nameof(request.Version), "Phiên bản dữ liệu không hợp lệ. Vui lòng tải lại trang."));
        if (request.NewPassword is not null && !IsValidPassword(request.NewPassword))
            errors.Add(new(nameof(request.NewPassword), "Mật khẩu phải có từ 6 đến 128 ký tự và không được chỉ chứa khoảng trắng."));
        return errors;
    }

    private static void ValidateRights(IReadOnlyCollection<string>? rights, List<AccountAdminFieldError> errors)
    {
        if (rights is null) return;
        if (rights.Any(x => !StoreRights.IsKnown(x)))
            errors.Add(new("Rights", "Có quyền không hợp lệ hoặc không được cấp cho nhân viên. Vui lòng tải lại trang."));
        else if (rights.Any(StoreRights.NeedsViewCost) && !rights.Contains(StoreRights.ViewCost))
            errors.Add(new("Rights", "Quyền lập phiếu mua hoặc sửa danh mục phải đi kèm quyền xem giá mua."));
    }

    private static List<AccountAdminFieldError> ValidateCommon(string? fullName, string? username)
    {
        var errors = new List<AccountAdminFieldError>();
        if (string.IsNullOrWhiteSpace(fullName))
            errors.Add(new("FullName", "Vui lòng nhập họ tên nhân viên."));
        else if (fullName.Length > 100)
            errors.Add(new("FullName", "Họ tên không vượt quá 100 ký tự."));
        if (!IsValidIdentifier(username, 50))
            errors.Add(new("Username", "Tên đăng nhập không hợp lệ."));
        return errors;
    }

    // Compare the form with current DB state, including password changes, without exposing its hash.
    public static string EditVersion(NguoiDung user) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { user.MaNV, user.TenNV, user.TenDangNhap,
            user.VaiTro, user.TinhTrang, user.CoQuyenChuyenNguoc, user.MatKhau,
            Quyens = user.Quyens.OrderBy(x => x.MaQuyen, StringComparer.Ordinal).Select(x => new { x.MaQuyen, x.DuocCap }) })));
}
