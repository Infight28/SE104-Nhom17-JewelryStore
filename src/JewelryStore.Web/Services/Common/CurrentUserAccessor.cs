using System.Security.Claims;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Auth;

namespace JewelryStore.Web.Services.Common;

public interface ICurrentUserAccessor { ActorContext GetCurrentUser(); }
public interface IClock { DateOnly Today { get; } DateTime UtcNow { get; } }

public sealed class SystemClock : IClock
{
    public DateOnly Today => ValidationHelpers.TodayVietnamDate();
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class HttpContextCurrentUserAccessor(IHttpContextAccessor accessor) : ICurrentUserAccessor
{
    public ActorContext GetCurrentUser()
    {
        var context = accessor.HttpContext;
        var principal = context?.User;
        if (principal?.Identity?.IsAuthenticated == true)
        {
            var id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var name = principal.FindFirstValue(ClaimTypes.Name) ?? id;
            return ActorContext.ForRole(id, name, ParseRole(principal.FindFirstValue(ClaimTypes.Role)),
                principal.FindAll(AuthConstants.RightClaim).Select(x => x.Value));
        }

        return new ActorContext();
    }

    private static UserRole ParseRole(string? role) => role?.Trim().ToLowerInvariant() switch
    {
        "quanly" => UserRole.Manager,
        "nhanvienbanhang" => UserRole.SalesStaff,
        "nhanvienkho" => UserRole.WarehouseStaff,
        _ => UserRole.Unknown
    };
}
