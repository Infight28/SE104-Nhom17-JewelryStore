namespace JewelryStore.Web.Services.Auth;

public static class AuthConstants
{
    public const string Scheme = "SevenTeenCookie";
    public const string CookieName = "SevenTeenJewellers.Auth";
    public const string Manager = "QuanLy";
    public const string Sales = "NhanVienBanHang";
    public const string Warehouse = "NhanVienKho";
    public const string ActiveStatus = "Đang làm việc";
    public const string PasswordVersionClaim = "jewelry:password-version";
    public const string RightClaim = "jewelry:right";
    public const string UsernameClaim = "jewelry:username";

    public static bool IsKnownRole(string? role) => role is Manager or Sales or Warehouse;

    public static string RoleDisplay(string? role) => role switch
    {
        Manager => "Quản lý",
        Sales => "Nhân viên bán hàng",
        Warehouse => "Nhân viên kho",
        _ => "Không xác định"
    };
}
