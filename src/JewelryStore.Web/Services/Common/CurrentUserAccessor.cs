using System.Security.Claims;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Services.Common;

public interface ICurrentUserAccessor { ActorContext GetCurrentUser(); }
public interface IClock { DateOnly Today { get; } DateTime UtcNow { get; } }

public sealed class SystemClock : IClock
{
    public DateOnly Today => ValidationHelpers.TodayVietnamDate();
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class HttpContextCurrentUserAccessor(IHttpContextAccessor accessor, IHostEnvironment environment) : ICurrentUserAccessor
{
    public ActorContext GetCurrentUser()
    {
        var context = accessor.HttpContext;
        var principal = context?.User;
        if (principal?.Identity?.IsAuthenticated == true)
        {
            var id = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var name = principal.FindFirstValue(ClaimTypes.Name) ?? id;
            return ActorContext.ForRole(id, name, ParseRole(principal.FindFirstValue(ClaimTypes.Role)));
        }

        // Chỉ thử API local trước khi ghép nhánh đăng nhập.
        // Request vẫn đối chiếu mã, vai trò và tình trạng với NGUOIDUNG.
        if (environment.IsDevelopment() && context is not null)
        {
            var id = context.Request.Headers["X-Dev-User-Id"].FirstOrDefault();
            var role = context.Request.Headers["X-Dev-Role"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(id))
            {
                var name = context.Request.Headers["X-Dev-User-Name"].FirstOrDefault() ?? id;
                return ActorContext.ForRole(id.Trim(), name.Trim(), ParseRole(role));
            }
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
