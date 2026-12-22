using System.Globalization;
using System.Security.Claims;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace JewelryStore.Tests.Common;

public class BackendRulesTests
{
    [Theory]
    [InlineData("QuanLy", UserRole.Manager, false, false)]
    [InlineData("NhanVienKho", UserRole.WarehouseStaff, true, false)]
    [InlineData("NhanVienBanHang", UserRole.SalesStaff, false, true)]
    public void Canonical_role_claims_have_the_correct_permissions(string claim, UserRole role, bool purchase, bool sale)
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, "NV_TEST"), new Claim(ClaimTypes.Role, claim)
            ], "test"))
        };
        var actor = new HttpContextCurrentUserAccessor(
            new HttpContextAccessor { HttpContext = context }, new TestEnvironment("Production")).GetCurrentUser();
        Assert.Equal(role, actor.Role);
        Assert.Equal(purchase, actor.EffectiveCanCreatePurchase);
        Assert.Equal(sale, actor.EffectiveCanCreateSale);
    }

    [Theory]
    [InlineData("")]
    [InlineData("NhanVien")]
    [InlineData("Admin")]
    [InlineData("unexpected")]
    public void Unknown_role_does_not_grant_sales_permission(string claim)
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, "NV_TEST"), new Claim(ClaimTypes.Role, claim)
            ], "test"))
        };
        var actor = new HttpContextCurrentUserAccessor(
            new HttpContextAccessor { HttpContext = context }, new TestEnvironment("Production")).GetCurrentUser();
        Assert.False(actor.IsAuthenticated);
        Assert.False(actor.EffectiveCanCreateSale);
        Assert.False(actor.EffectiveCanCreatePurchase);
    }

    [Fact]
    public void Production_ignores_development_role_headers()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Dev-User-Id"] = "QL_TEST";
        context.Request.Headers["X-Dev-Role"] = "QuanLy";
        var actor = new HttpContextCurrentUserAccessor(
            new HttpContextAccessor { HttpContext = context }, new TestEnvironment("Production")).GetCurrentUser();
        Assert.False(actor.IsAuthenticated);
    }

    [Theory]
    [InlineData("100.01", "0.01", "101.01")]
    [InlineData("123.45", "0.10", "135.80")]
    [InlineData("1000000", "0.10", "1100000")]
    public void Selling_price_uses_ratio_and_two_decimal_rounding(string price, string ratio, string expected)
    {
        static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);
        Assert.Equal(D(expected), ValidationHelpers.CalculateSellingPrice(D(price), D(ratio)));
    }

    [Fact]
    public async Task Anonymous_read_request_is_rejected_before_database_access()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options);
        var filter = new BackendAccessFilter(db, new FakeCurrentUserAccessor(new ActorContext()));
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        var executing = new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), new object());
        var called = false;
        await filter.OnActionExecutionAsync(executing, () =>
        {
            called = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, [], new object()));
        });
        Assert.IsType<UnauthorizedObjectResult>(executing.Result);
        Assert.False(called);
    }

    [Theory]
    [InlineData("JewelryStore_Dev")]
    [InlineData("JewelryStore_SE104_Dev")]
    [InlineData("tempdb")]
    [InlineData("JewelryStore_Test_existing")]
    public void Test_harness_refuses_non_master_input(string database)
    {
        Assert.Throws<InvalidOperationException>(() => TestDatabaseGuard.CreateConnection(
            $"Server=unused;Database={database};Integrated Security=true", new string('a', 32)));
    }

    [Fact]
    public void Test_cleanup_only_accepts_its_own_generated_database()
    {
        var connection = TestDatabaseGuard.CreateConnection(
            "Server=unused;Database=master;Integrated Security=true", new string('a', 32));
        TestDatabaseGuard.RequireOwnedDatabase(connection, "JewelryStore_Test_" + new string('a', 32));
        Assert.Throws<InvalidOperationException>(() =>
            TestDatabaseGuard.RequireOwnedDatabase(connection, "JewelryStore_Test_" + new string('b', 32)));
        Assert.Throws<InvalidOperationException>(() =>
            TestDatabaseGuard.RequireOwnedDatabase("Server=unused;Database=JewelryStore_Dev", "JewelryStore_Dev"));
    }

    [SqlServerFact]
    public async Task Canonical_migrations_and_model_remain_in_sync()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var db = fixture.OpenContext();
        Assert.Equal(21, db.Model.GetEntityTypes().Count());
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(2, (await db.Database.GetAppliedMigrationsAsync()).Count());
        Assert.Equal(.5m, (await db.ThamSos.SingleAsync()).TiLeTraTruoc);
    }

    [SqlServerFact]
    public async Task Inactive_user_cannot_write_even_with_valid_role_claim()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var db = fixture.OpenContext();
        await db.NguoiDungs.Where(x => x.MaNV == "KHO_TEST")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TinhTrang, "Đã nghỉ việc"));
        var result = await BackendRules.ValidateActorAsync(db,
            ActorContext.ForRole("KHO_TEST", "Kho", UserRole.WarehouseStaff));
        Assert.False(result.Succeeded);
    }

    private sealed class TestEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
