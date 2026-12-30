using System.Security.Claims;
using JewelryStore.Web.Models.Entities;
using Microsoft.AspNetCore.Authorization;

namespace JewelryStore.Web.Services.Auth;

public sealed record StoreRight(string Code, string Label, string Group);

/// <summary>
/// Quyền cấp được cho từng nhân viên. Vai trò là bộ quyền mặc định, bảng QUYENNGUOIDUNG chỉ lưu phần khác mặc định.
/// Duyệt phiếu, chốt/khóa kỳ, thay đổi quy định, tài khoản và phân quyền không nằm ở đây: chỉ vai trò Quản lý có.
/// </summary>
public static class StoreRights
{
    public const string Sale = "LapPhieuBan";
    public const string Service = "LapPhieuDichVu";
    public const string Purchase = "LapPhieuMua";
    public const string Stocktake = "LapPhieuKiemKe";
    public const string ViewCost = "XemGiaMua";
    public const string Catalog = "QuanLyDanhMuc";
    public const string InventoryReport = "XemBaoCaoTon";
    public const string RevenueReport = "XemBaoCaoDoanhThu";

    private const string Vouchers = "Chứng từ";
    private const string CatalogAndReports = "Danh mục và báo cáo";

    public static readonly IReadOnlyList<StoreRight> All =
    [
        new(Sale, "Lập phiếu bán", Vouchers),
        new(Service, "Lập phiếu dịch vụ, thu tiền, giao đồ", Vouchers),
        new(Purchase, "Lập và sửa phiếu mua", Vouchers),
        new(Stocktake, "Lập và sửa phiếu kiểm kê", Vouchers),
        new(ViewCost, "Xem giá mua và % lợi nhuận", CatalogAndReports),
        new(Catalog, "Thêm, sửa, xóa danh mục", CatalogAndReports),
        new(InventoryReport, "Báo cáo tồn kho", CatalogAndReports),
        new(RevenueReport, "Báo cáo doanh thu", CatalogAndReports)
    ];

    public static readonly IReadOnlyList<string> ManagerOnly =
        ["Duyệt phiếu mua, xác nhận kiểm kê", "Chốt và khóa kỳ báo cáo", "Thay đổi quy định", "Tài khoản và phân quyền"];

    // Hai quyền này phải nhập hoặc sửa giá mua nên không thể ẩn giá mua.
    public static bool NeedsViewCost(string right) => right is Purchase or Catalog;
    public static bool IsKnown(string? right) => All.Any(x => x.Code == right);

    public static IReadOnlySet<string> DefaultsFor(string? role) => new HashSet<string>(role switch
    {
        AuthConstants.Manager => [ViewCost, Catalog, InventoryReport, RevenueReport],
        AuthConstants.Sales => [Sale, Service],
        AuthConstants.Warehouse => [Purchase, Stocktake, ViewCost, InventoryReport],
        _ => Array.Empty<string>()
    });

    /// <summary>Quyền thực tế. <paramref name="user"/> phải được đọc kèm Quyens.</summary>
    public static IReadOnlySet<string> EffectiveFor(NguoiDung user)
    {
        var rights = new HashSet<string>(DefaultsFor(user.VaiTro));
        if (!EmployeeAccountRules.IsEmployeeRole(user.VaiTro)) return rights;
        foreach (var item in user.Quyens.Where(x => IsKnown(x.MaQuyen)))
        {
            if (item.DuocCap) rights.Add(item.MaQuyen);
            else rights.Remove(item.MaQuyen);
        }
        return rights;
    }

    /// <summary>Ghi phần khác với mặc định của vai trò hiện tại vào <paramref name="user"/>.</summary>
    public static void Assign(NguoiDung user, IReadOnlySet<string> rights)
    {
        var defaults = DefaultsFor(user.VaiTro);
        foreach (var right in All.Select(x => x.Code))
        {
            var granted = rights.Contains(right);
            var existing = user.Quyens.SingleOrDefault(x => x.MaQuyen == right);
            if (granted == defaults.Contains(right))
            {
                if (existing is not null) user.Quyens.Remove(existing);
            }
            else if (existing is null) user.Quyens.Add(new QuyenNguoiDung { MaNV = user.MaNV, MaQuyen = right, DuocCap = granted });
            else existing.DuocCap = granted;
        }
    }

    public static string Describe(IEnumerable<string> rights)
    {
        var text = string.Join(", ", All.Select(x => x.Code).Intersect(rights));
        return text.Length == 0 ? "Không có" : text;
    }

    public static string PolicyName(string right) => "right:" + right;
    public static bool HasRight(this ClaimsPrincipal user, string right) => user.HasClaim(AuthConstants.RightClaim, right);
}

/// <summary>Chặn ở máy chủ khi tài khoản không có quyền tương ứng trong <see cref="StoreRights"/>.</summary>
public sealed class RequireRightAttribute : AuthorizeAttribute
{
    public RequireRightAttribute(string right) => Policy = StoreRights.PolicyName(right);
}
