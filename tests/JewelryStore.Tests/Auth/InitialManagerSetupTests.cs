using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class InitialManagerSetupTests
{
    [SqlServerFact]
    public async Task CreatesFirstManagerOnlyAndRerunPreservesHashAndExistingEmployees()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var db = fixture.OpenContext();
        await db.NguoiDungs.Where(x => x.VaiTro == AuthConstants.Manager).ExecuteDeleteAsync();
        await using var services = Services(fixture);
        Assert.True(await InitialManagerSetup.RunAsync(services, "QL_FIRST", "Quản lý đầu tiên", "first_manager", "Initial-manager-2026!"));
        var first = await db.NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "QL_FIRST");
        Assert.Equal(AuthConstants.Manager, first.VaiTro);
        Assert.Equal(AuthConstants.ActiveStatus, first.TinhTrang);
        Assert.NotEqual("Initial-manager-2026!", first.MatKhau);
        Assert.NotEqual(PasswordVerificationResult.Failed, new PasswordHasher<NguoiDung>()
            .VerifyHashedPassword(first, first.MatKhau, "Initial-manager-2026!"));
        Assert.False(await InitialManagerSetup.RunAsync(services, "QL_OTHER", "Khác", "other_manager", "Another-password!"));
        var after = await db.NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "QL_FIRST");
        Assert.Equal(first.MatKhau, after.MatKhau);
        Assert.Equal(4, await db.NguoiDungs.CountAsync());
    }

    [SqlServerFact]
    public async Task DoesNotOverwriteAnEmployeeOrRecoverAnInactiveManager()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var db = fixture.OpenContext();
        await using var services = Services(fixture);
        await db.NguoiDungs.Where(x => x.VaiTro == AuthConstants.Manager)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.TinhTrang, EmployeeAccountRules.InactiveStatus));
        await Assert.ThrowsAsync<InvalidOperationException>(() => InitialManagerSetup.RunAsync(services,
            "QL_FIRST", "Quản lý", "first_manager", "Initial-manager-2026!"));
        Assert.Equal(4, await db.NguoiDungs.CountAsync());
        await db.NguoiDungs.Where(x => x.VaiTro == AuthConstants.Manager).ExecuteDeleteAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => InitialManagerSetup.RunAsync(services,
            "QL_FIRST", "Quản lý", "KHO_TEST", "Initial-manager-2026!"));
        Assert.Equal(3, await db.NguoiDungs.CountAsync());
    }

    private static ServiceProvider Services(TestDatabase fixture)
    {
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(fixture.ConnectionString));
        services.AddScoped<IPasswordHasher<NguoiDung>, PasswordHasher<NguoiDung>>();
        return services.BuildServiceProvider();
    }
}
