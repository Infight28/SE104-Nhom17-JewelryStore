using System.Security.Claims;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JewelryStore.Tests.TestSupport;

public sealed class AuthWebFactory : WebApplicationFactory<global::Program>
{
    // Synthetic test credentials are never installed in a development/user database.
    public const string TestPassword = "Test-auth-42!";
    public TestDatabase Database { get; }

    private AuthWebFactory(TestDatabase database) => Database = database;

    public static async Task<AuthWebFactory> CreateAsync()
    {
        var database = await TestDatabase.CreateAsync();
        try
        {
            var db = database.OpenContext();
            var hasher = new PasswordHasher<NguoiDung>();
            foreach (var user in await db.NguoiDungs.ToListAsync())
            {
                user.TenNV = "HTTP " + user.MaNV;
                user.MatKhau = hasher.HashPassword(user, TestPassword);
            }
            await db.SaveChangesAsync();
            return new AuthWebFactory(database);
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    public HttpClient CreateBrowser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true,
        BaseAddress = new Uri("https://localhost")
    });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development is intentional: forged legacy development headers must also fail here.
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = Database.ConnectionString }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(Database.ConnectionString));
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(Database.Clock);
            // This probe observes the HTTP-authenticated principal; it never supplies an actor.
            services.AddControllers().AddApplicationPart(typeof(AuthClaimsProbeController).Assembly);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await Database.DisposeAsync();
    }
}

[ApiController]
[Authorize]
[Route("__auth-test/claims")]
public sealed class AuthClaimsProbeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
        name = User.FindFirstValue(ClaimTypes.Name),
        role = User.FindFirstValue(ClaimTypes.Role)
    });
}
