using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Services.Auth;

public static class EmployeeAccountRules
{
    public const string InactiveStatus = "Đã nghỉ việc";

    public static bool IsEmployeeRole(string? role) => role is AuthConstants.Sales or AuthConstants.Warehouse;
    public static bool IsValidStatus(string? status) => status is AuthConstants.ActiveStatus or InactiveStatus;
    public static bool IsValidPassword(string? password) => !string.IsNullOrWhiteSpace(password) && password.Length is >= 6 and <= 128;
    public static bool IsValidIdentifier(string? value, int maxLength) => !string.IsNullOrWhiteSpace(value)
        && value.Length <= maxLength && Regex.IsMatch(value, @"\A[A-Za-z0-9_.-]+\z");

    // Compare the form with current DB state, including password changes, without exposing its hash.
    public static string EditVersion(NguoiDung user) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { user.MaNV, user.TenNV, user.TenDangNhap,
            user.VaiTro, user.TinhTrang, user.CoQuyenChuyenNguoc, user.MatKhau })));
}
