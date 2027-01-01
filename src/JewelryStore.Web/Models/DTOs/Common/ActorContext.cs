using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Auth;

namespace JewelryStore.Web.Models.DTOs.Common;

public sealed class ActorContext
{
    public string UserId { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public IReadOnlySet<string> Rights { get; init; } = new HashSet<string>();

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(UserId) && Role != UserRole.Unknown;
    private bool IsManager => IsAuthenticated && Role == UserRole.Manager;
    private bool Has(string right) => IsAuthenticated && Rights.Contains(right);

    // Quản lý duyệt phiếu nên không lập phiếu.
    public bool EffectiveCanCreatePurchase => !IsManager && Has(StoreRights.Purchase);
    public bool EffectiveCanCreateStocktake => !IsManager && Has(StoreRights.Stocktake);
    public bool EffectiveCanCreateSale => !IsManager && Has(StoreRights.Sale);
    public bool EffectiveCanCreateService => !IsManager && Has(StoreRights.Service);
    public bool EffectiveCanManageCatalog => Has(StoreRights.Catalog);
    public bool EffectiveCanViewInventoryReport => Has(StoreRights.InventoryReport);
    public bool EffectiveCanViewRevenueReport => Has(StoreRights.RevenueReport);

    // Chỉ theo vai trò, không cấp được cho nhân viên.
    public bool EffectiveCanApproveVouchers => IsManager;
    public bool EffectiveCanManagePeriods => IsManager;
    public bool EffectiveCanManageSettings => IsManager;

    /// <summary>Tài khoản có đúng quyền mặc định của vai trò, trừ khi truyền <paramref name="rights"/>.</summary>
    public static ActorContext ForRole(string userId, string fullName, UserRole role, IEnumerable<string>? rights = null)
    {
        var name = role switch
        {
            UserRole.Manager => AuthConstants.Manager,
            UserRole.SalesStaff => AuthConstants.Sales,
            UserRole.WarehouseStaff => AuthConstants.Warehouse,
            _ => null
        };
        return name is null ? new() : new()
        {
            UserId = userId, FullName = fullName, Role = role,
            Rights = new HashSet<string>(rights ?? StoreRights.DefaultsFor(name))
        };
    }
}
