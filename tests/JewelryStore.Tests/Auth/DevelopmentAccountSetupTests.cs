using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace JewelryStore.Tests.Auth;

[CollectionDefinition(nameof(DevelopmentAccountSetupCollection), DisableParallelization = true)]
public sealed class DevelopmentAccountSetupCollection { }

[Collection(nameof(DevelopmentAccountSetupCollection))]
public sealed class DevelopmentAccountSetupTests
{
    [SqlServerFact]
    public async Task CreatesThreeDemoAccountsWithCanonicalRolesAndVerifiablePasswords()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using var services = CreateServices(fixture);
        using var passwords = new SetupPasswords("ManagerSetup!2026", "SalesSetup!2026", "WarehouseSetup!2026");

        await DevelopmentAccountSetup.RunAsync(services, new DevelopmentEnvironment());

        var db = fixture.OpenContext();
        var expected = new[]
        {
            (Id: "QL_DEMO", Username: "ql_demo", Role: "QuanLy", Password: "ManagerSetup!2026"),
            (Id: "BH_DEMO", Username: "ban_demo", Role: "NhanVienBanHang", Password: "SalesSetup!2026"),
            (Id: "KHO_DEMO", Username: "kho_demo", Role: "NhanVienKho", Password: "WarehouseSetup!2026")
        };
        var hasher = new PasswordHasher<NguoiDung>();
        foreach (var account in expected)
        {
            var user = await db.NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == account.Id);
            Assert.Equal(account.Username, user.TenDangNhap);
            Assert.Equal(account.Role, user.VaiTro);
            Assert.Equal("Đang làm việc", user.TinhTrang);
            Assert.False(user.CoQuyenChuyenNguoc);
            Assert.NotEqual(account.Password, user.MatKhau);
            Assert.NotEqual(PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(user, user.MatKhau, account.Password));
        }
        Assert.Equal(7, await db.NguoiDungs.CountAsync()); // The four original fixture accounts remain.
    }

    [SqlServerFact]
    public async Task RerunPreservesExistingPasswordsInactiveStatusAndPermissions()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using var services = CreateServices(fixture);
        using var passwords = new SetupPasswords("ManagerSetup!2026", "SalesSetup!2026", "WarehouseSetup!2026");
        await DevelopmentAccountSetup.RunAsync(services, new DevelopmentEnvironment());
        var db = fixture.OpenContext();
        await db.NguoiDungs.Where(x => x.MaNV == "QL_DEMO").ExecuteUpdateAsync(update => update
            .SetProperty(x => x.TinhTrang, "Đã nghỉ việc")
            .SetProperty(x => x.CoQuyenChuyenNguoc, true)
            .SetProperty(x => x.TenNV, "Tên quản lý được giữ nguyên"));
        var before = await db.NguoiDungs.AsNoTracking().ToDictionaryAsync(x => x.MaNV);

        using (var changedPasswords = new SetupPasswords("DifferentManager!2026", "DifferentSales!2026", "DifferentWarehouse!2026"))
            await DevelopmentAccountSetup.RunAsync(services, new DevelopmentEnvironment());

        var after = await fixture.OpenContext().NguoiDungs.AsNoTracking().ToDictionaryAsync(x => x.MaNV);
        Assert.Equal(7, after.Count);
        foreach (var id in new[] { "QL_DEMO", "BH_DEMO", "KHO_DEMO" })
        {
            Assert.Equal(before[id].MatKhau, after[id].MatKhau);
            Assert.Equal(before[id].TinhTrang, after[id].TinhTrang);
            Assert.Equal(before[id].CoQuyenChuyenNguoc, after[id].CoQuyenChuyenNguoc);
            Assert.Equal(before[id].TenNV, after[id].TenNV);
            Assert.Equal(before[id].TenDangNhap, after[id].TenDangNhap);
            Assert.Equal(before[id].VaiTro, after[id].VaiTro);
        }
    }

    [SqlServerFact]
    public async Task LastAccountUsernameCollisionLeavesEarlierAccountsUncreated()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using var services = CreateServices(fixture);
        using var passwords = new SetupPasswords("ManagerSetup!2026", "SalesSetup!2026", "WarehouseSetup!2026");
        var db = fixture.OpenContext();
        var existing = new NguoiDung
        {
            MaNV = "OTHER_KHO", TenDangNhap = "kho_demo", TenNV = "Tài khoản kho đã tồn tại",
            VaiTro = "NhanVienKho", TinhTrang = "Đã nghỉ việc", CoQuyenChuyenNguoc = true
        };
        existing.MatKhau = new PasswordHasher<NguoiDung>().HashPassword(existing, "ExistingWarehouse!2026");
        db.NguoiDungs.Add(existing);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DevelopmentAccountSetup.RunAsync(services, new DevelopmentEnvironment()));

        var check = fixture.OpenContext();
        Assert.False(await check.NguoiDungs.AnyAsync(x =>
            x.MaNV == "QL_DEMO" || x.MaNV == "BH_DEMO" || x.MaNV == "KHO_DEMO"));
        Assert.Equal(5, await check.NguoiDungs.CountAsync());
        var preserved = await check.NguoiDungs.AsNoTracking().SingleAsync(x => x.TenDangNhap == "kho_demo");
        Assert.Equal("OTHER_KHO", preserved.MaNV);
        Assert.Equal(existing.MatKhau, preserved.MatKhau);
        Assert.Equal(existing.TenNV, preserved.TenNV);
        Assert.Equal("NhanVienKho", preserved.VaiTro);
        Assert.Equal("Đã nghỉ việc", preserved.TinhTrang);
        Assert.True(preserved.CoQuyenChuyenNguoc);
    }

    private static ServiceProvider CreateServices(TestDatabase fixture)
    {
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(fixture.ConnectionString));
        services.AddScoped<IPasswordHasher<NguoiDung>, PasswordHasher<NguoiDung>>();
        return services.BuildServiceProvider();
    }

    private sealed class DevelopmentEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Account setup tests";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class SetupPasswords : IDisposable
    {
        private static readonly string[] Names =
        [
            "JEWELRY_SETUP_MANAGER_PASSWORD", "JEWELRY_SETUP_SALES_PASSWORD", "JEWELRY_SETUP_WAREHOUSE_PASSWORD"
        ];
        private readonly string?[] previous = Names.Select(Environment.GetEnvironmentVariable).ToArray();

        internal SetupPasswords(string manager, string sales, string warehouse)
        {
            var values = new[] { manager, sales, warehouse };
            for (var index = 0; index < Names.Length; index++)
                Environment.SetEnvironmentVariable(Names[index], values[index]);
        }

        public void Dispose()
        {
            for (var index = 0; index < Names.Length; index++)
                Environment.SetEnvironmentVariable(Names[index], previous[index]);
        }
    }
}
