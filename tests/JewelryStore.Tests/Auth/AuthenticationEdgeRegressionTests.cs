using System.Text;
using System.Threading.RateLimiting;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Data;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class AuthenticationEdgeRegressionTests
{
    [Fact]
    public async Task LoginRateLimitResponseDeclaresUtf8AndPreservesVietnameseMessage()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddStoreAuthentication(development: true);
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
        Assert.NotNull(options.OnRejected);

        using var limiter = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
        {
            PermitLimit = 1, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = false
        });
        using var accepted = limiter.AttemptAcquire();
        using var rejected = limiter.AttemptAcquire();
        Assert.True(accepted.IsAcquired);
        Assert.False(rejected.IsAcquired);
        using var body = new MemoryStream();
        var http = new DefaultHttpContext();
        http.Response.Body = body;
        http.Response.StatusCode = options.RejectionStatusCode;

        await options.OnRejected!(new OnRejectedContext { HttpContext = http, Lease = rejected }, CancellationToken.None);

        Assert.Equal("text/plain; charset=utf-8", http.Response.ContentType);
        Assert.Equal("60", http.Response.Headers.RetryAfter.ToString());
        Assert.Equal("Bạn đã thử đăng nhập nhiều lần. Vui lòng chờ một phút rồi thử lại.",
            Encoding.UTF8.GetString(body.ToArray()));
    }

    [SqlServerFact]
    public async Task ChangingPasswordRejectsWhitespaceWithoutChangingStoredCredential()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var authentication = scope.ServiceProvider.GetRequiredService<AccountAuthenticationService>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var originalHash = await db.NguoiDungs.AsNoTracking().Where(x => x.MaNV == "KHO_TEST")
            .Select(x => x.MatKhau).SingleAsync();

        foreach (var password in new[] { "      ", "\t\t\t\t\t\t", new string('\u00a0', 6) })
        {
            var result = await authentication.ChangePasswordAsync("KHO_TEST", AuthWebFactory.TestPassword,
                password, CancellationToken.None);
            Assert.Null(result.User);
            Assert.NotNull(result.Error);
            Assert.Contains("khoảng trắng", result.Error);
            var currentHash = await db.NguoiDungs.AsNoTracking().Where(x => x.MaNV == "KHO_TEST")
                .Select(x => x.MatKhau).SingleAsync();
            Assert.Equal(originalHash, currentHash);
        }

        Assert.NotNull(await authentication.AuthenticateAsync("KHO_TEST", AuthWebFactory.TestPassword,
            CancellationToken.None));
    }

    [SqlServerFact]
    public async Task PasswordWithSurroundingWhitespaceRemainsUnchangedWhenSaved()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await using var scope = factory.Services.CreateAsyncScope();
        var authentication = scope.ServiceProvider.GetRequiredService<AccountAuthenticationService>();
        const string password = "  Next-auth-42!  ";

        var result = await authentication.ChangePasswordAsync("KHO_TEST", AuthWebFactory.TestPassword,
            password, CancellationToken.None);

        Assert.NotNull(result.User);
        Assert.Null(result.Error);
        Assert.NotNull(await authentication.AuthenticateAsync("KHO_TEST", password, CancellationToken.None));
        Assert.Null(await authentication.AuthenticateAsync("KHO_TEST", password.Trim(), CancellationToken.None));
        Assert.Null(await authentication.AuthenticateAsync("KHO_TEST", AuthWebFactory.TestPassword, CancellationToken.None));
    }
}
