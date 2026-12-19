using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Common;

/// <summary>
/// Đại diện người dùng hiện tại do tầng Auth (Viễn) cung cấp qua ClaimsPrincipal.
/// Quy tắc cứng theo ROLE_MATRIX.md:
/// - Quản lý (Manager) KHÔNG bao giờ được lập/sửa/hủy phiếu mua/bán để tách bạch trách nhiệm.
/// - Người lập phiếu KHÔNG được tự duyệt hoặc tự từ chối phiếu của chính mình.
/// </summary>
public sealed class ActorContext
{
    public string UserId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public bool CanManageCatalog { get; init; }
    public bool CanCreatePurchase { get; init; }
    public bool CanCreateSale { get; init; }
    public bool CanApproveVouchers { get; init; }
    public bool CanViewReports { get; init; }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(UserId);

    /// <summary>
    /// Quản lý bị khóa cứng quyền lập/sửa/hủy chứng từ dù cấu hình quyền có bật.
    /// </summary>
    public bool EffectiveCanCreatePurchase => IsAuthenticated && Role != UserRole.Manager && CanCreatePurchase;

    public bool EffectiveCanCreateSale => IsAuthenticated && Role != UserRole.Manager && CanCreateSale;

    public bool EffectiveCanApproveVouchers => IsAuthenticated && CanApproveVouchers;

    public bool EffectiveCanManageCatalog => IsAuthenticated && CanManageCatalog;

    public bool EffectiveCanViewReports => IsAuthenticated && CanViewReports;

    public static ActorContext ForRole(string userId, string fullName, UserRole role) => role switch
    {
        UserRole.Manager => new ActorContext
        {
            UserId = userId,
            FullName = fullName,
            Role = UserRole.Manager,
            CanManageCatalog = true,
            CanCreatePurchase = false,
            CanCreateSale = false,
            CanApproveVouchers = true,
            CanViewReports = true
        },
        UserRole.WarehouseStaff => new ActorContext
        {
            UserId = userId,
            FullName = fullName,
            Role = UserRole.WarehouseStaff,
            CanManageCatalog = false,
            CanCreatePurchase = true,
            CanCreateSale = false,
            CanApproveVouchers = false,
            CanViewReports = false
        },
        _ => new ActorContext
        {
            UserId = userId,
            FullName = fullName,
            Role = UserRole.SalesStaff,
            CanManageCatalog = false,
            CanCreatePurchase = false,
            CanCreateSale = true,
            CanApproveVouchers = false,
            CanViewReports = false
        }
    };
}
