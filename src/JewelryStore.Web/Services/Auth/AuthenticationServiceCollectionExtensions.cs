using System.Threading.RateLimiting;
using JewelryStore.Web.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace JewelryStore.Web.Services.Auth;

public static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddStoreAuthentication(this IServiceCollection services, bool development)
    {
        services.AddScoped<IPasswordHasher<NguoiDung>, PasswordHasher<NguoiDung>>();
        services.AddScoped<AccountAuthenticationService>();
        services.AddScoped<IAccountAdminService, AccountAdminService>();
        services.AddScoped<AccountCookieEvents>();
        services.AddAuthentication(AuthConstants.Scheme).AddCookie(AuthConstants.Scheme, options =>
        {
            options.Cookie.Name = AuthConstants.CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
            options.EventsType = typeof(AccountCookieEvents);
        });
        services.AddAuthorization(options =>
        {
            var policy = new AuthorizationPolicyBuilder(AuthConstants.Scheme)
                .RequireAuthenticatedUser()
                .RequireRole(AuthConstants.Manager, AuthConstants.Sales, AuthConstants.Warehouse)
                .Build();
            options.DefaultPolicy = policy;
            options.FallbackPolicy = policy;
            foreach (var right in StoreRights.All)
                options.AddPolicy(StoreRights.PolicyName(right.Code), new AuthorizationPolicyBuilder(policy)
                    .RequireClaim(AuthConstants.RightClaim, right.Code).Build());
        });
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SecurePolicy = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.Response.WriteAsync(
                    "Bạn đã thử đăng nhập nhiều lần. Vui lòng chờ một phút rồi thử lại.", cancellationToken);
            };
        });
        return services;
    }
}
