using System.Security.Claims;
using JewelryStore.Web.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Auth;

public sealed class AccountCookieEvents(ApplicationDbContext db) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var id = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrWhiteSpace(id) ? null : await db.NguoiDungs.AsNoTracking().Include(x => x.Quyens)
            .SingleOrDefaultAsync(x => x.MaNV == id, context.HttpContext.RequestAborted);
        if (!AccountAuthenticationService.IsActive(user)
            || user!.VaiTro != principal?.FindFirstValue(ClaimTypes.Role)
            || AccountAuthenticationService.PasswordVersion(user.MatKhau)
                != principal?.FindFirstValue(AuthConstants.PasswordVersionClaim))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(AuthConstants.Scheme);
            return;
        }

        // Quyền luôn đọc lại từ Database ở mỗi yêu cầu, không tin quyền có sẵn trong cookie.
        context.ReplacePrincipal(AccountAuthenticationService.CreatePrincipal(user, StoreRights.EffectiveFor(user)));
        if (user.TenNV != principal!.FindFirstValue(ClaimTypes.Name)
            || user.TenDangNhap != principal.FindFirstValue(AuthConstants.UsernameClaim))
            context.ShouldRenew = true;
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (IsApiRequest(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        // Sau khi đăng nhập, trình duyệt quay lại bằng GET. Địa chỉ của POST (đăng xuất, duyệt, thu tiền...) không mở
        // được bằng GET nên không đưa vào ReturnUrl; người dùng về trang tổng quan.
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
            context.RedirectUri = context.Request.PathBase + context.Options.LoginPath;
        return base.RedirectToLogin(context);
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (IsApiRequest(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        return base.RedirectToAccessDenied(context);
    }

    /// <summary>Yêu cầu do JavaScript gọi: trả mã trạng thái, không chuyển trang và không kèm trang HTML.</summary>
    internal static bool IsApiRequest(HttpRequest request) => request.Path.StartsWithSegments("/api")
        || request.Path.Equals("/Account/Antiforgery", StringComparison.OrdinalIgnoreCase);
}
