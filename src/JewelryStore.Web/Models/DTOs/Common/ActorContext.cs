using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Common;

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

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(UserId) && Role != UserRole.Unknown;
    public bool EffectiveCanCreatePurchase => IsAuthenticated && Role == UserRole.WarehouseStaff && CanCreatePurchase;
    public bool EffectiveCanCreateSale => IsAuthenticated && Role == UserRole.SalesStaff && CanCreateSale;
    public bool EffectiveCanApproveVouchers => IsAuthenticated && Role == UserRole.Manager && CanApproveVouchers;
    public bool EffectiveCanManageCatalog => IsAuthenticated && Role == UserRole.Manager && CanManageCatalog;
    public bool EffectiveCanViewReports => IsAuthenticated && Role == UserRole.Manager && CanViewReports;
    public bool EffectiveCanViewInventoryReport => IsAuthenticated
        && Role is UserRole.Manager or UserRole.WarehouseStaff;

    public static ActorContext ForRole(string userId, string fullName, UserRole role) => role switch
    {
        UserRole.Manager => new() { UserId = userId, FullName = fullName, Role = role, CanManageCatalog = true, CanApproveVouchers = true, CanViewReports = true },
        UserRole.SalesStaff => new() { UserId = userId, FullName = fullName, Role = role, CanCreateSale = true },
        UserRole.WarehouseStaff => new() { UserId = userId, FullName = fullName, Role = role, CanCreatePurchase = true },
        _ => new()
    };
}
