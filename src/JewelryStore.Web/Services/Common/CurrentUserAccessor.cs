using System.Security.Claims;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Services.Common;

public interface ICurrentUserAccessor
{
    ActorContext GetCurrentUser();
}

public interface IClock
{
    DateOnly Today { get; }
    DateTime UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateOnly Today => ValidationHelpers.TodayVietnamDate();
    public DateTime UtcNow => DateTime.UtcNow;
}

/// <summary>
/// Đọc thông tin người dùng từ ClaimsPrincipal (do nhánh Auth của Viễn thiết lập).
/// Không bao giờ tin tưởng role gửi từ client trong môi trường Production.
/// </summary>
public sealed class HttpContextCurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IHostEnvironment _environment;

    public HttpContextCurrentUserAccessor(
        IHttpContextAccessor httpContextAccessor,
        IHostEnvironment environment)
    {
        _httpContextAccessor = httpContextAccessor;
        _environment = environment;
    }

    public ActorContext GetCurrentUser()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var principal = httpContext?.User;

        if (principal?.Identity?.IsAuthenticated == true)
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub")
                ?? string.Empty;
            var fullName = principal.FindFirstValue(ClaimTypes.Name)
                ?? principal.FindFirstValue("full_name")
                ?? userId;
            var roleClaim = principal.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            var role = ParseRole(roleClaim);

            var defaults = ActorContext.ForRole(userId, fullName, role);

            return new ActorContext
            {
                UserId = userId,
                FullName = fullName,
                Role = role,
                CanManageCatalog = ReadPermClaim(principal, "perm:manageCatalog", defaults.CanManageCatalog),
                CanCreatePurchase = role != UserRole.Manager && ReadPermClaim(principal, "perm:createPurchase", defaults.CanCreatePurchase),
                CanCreateSale = role != UserRole.Manager && ReadPermClaim(principal, "perm:createSale", defaults.CanCreateSale),
                CanApproveVouchers = ReadPermClaim(principal, "perm:approveVouchers", defaults.CanApproveVouchers),
                CanViewReports = ReadPermClaim(principal, "perm:viewReports", defaults.CanViewReports)
            };
        }

        // Chỉ hỗ trợ header mô phỏng trong Development khi nhánh Auth của Viễn chưa merge để tiện test API local.
        if (_environment.IsDevelopment() && httpContext is not null)
        {
            var devUserId = httpContext.Request.Headers["X-Dev-User-Id"].FirstOrDefault();
            var devRole = httpContext.Request.Headers["X-Dev-Role"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(devUserId) && !string.IsNullOrWhiteSpace(devRole))
            {
                var devName = httpContext.Request.Headers["X-Dev-User-Name"].FirstOrDefault() ?? devUserId;
                return ActorContext.ForRole(devUserId.Trim(), devName.Trim(), ParseRole(devRole));
            }
        }

        return new ActorContext();
    }

    private static UserRole ParseRole(string? roleText) =>
        (roleText ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "manager" or "admin" or "quanly" => UserRole.Manager,
            "kho" or "warehouse" or "warehousestaff" => UserRole.WarehouseStaff,
            _ => UserRole.SalesStaff
        };

    private static bool ReadPermClaim(ClaimsPrincipal principal, string claimType, bool fallback)
    {
        var claim = principal.FindFirstValue(claimType);
        return bool.TryParse(claim, out var value) ? value : fallback;
    }
}
