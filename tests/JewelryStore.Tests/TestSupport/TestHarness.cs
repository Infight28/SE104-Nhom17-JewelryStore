using System.Collections.Concurrent;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Purchases;
using JewelryStore.Web.Services.Sales;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.TestSupport;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION")))
            Skip = "Cần SQL Server test riêng và TEST_SQLSERVER_CONNECTION (Database=master).";
    }
}

public sealed class FakeCurrentUserAccessor(ActorContext actor) : ICurrentUserAccessor
{
    public ActorContext GetCurrentUser() => actor;
}

public sealed class FixedClock : IClock
{
    public DateOnly Today { get; set; } = new(2026, 12, 21);
    public DateTime UtcNow { get; set; } = new(2026, 12, 21, 8, 0, 0, DateTimeKind.Utc);
}

public sealed class TestDatabase : IAsyncDisposable
{
    public const string ProductCode = "SP_TEST";
    public const string DecimalProductCode = "SP_LE";
    public const string SupplierCode = "NCC_TEST";
    public string ConnectionString { get; }
    private string DatabaseName { get; }
    private readonly ConcurrentBag<ApplicationDbContext> _contexts = new();
    public FixedClock Clock { get; } = new();

    private TestDatabase(string connection)
    {
        ConnectionString = connection;
        DatabaseName = new SqlConnectionStringBuilder(connection).InitialCatalog;
    }

    public static async Task<TestDatabase> CreateAsync()
    {
        var server = Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION")
            ?? throw new InvalidOperationException("Chưa cấu hình SQL Server test.");
        var connection = TestDatabaseGuard.CreateConnection(server, Guid.NewGuid().ToString("N"));
        var fixture = new TestDatabase(connection);
        try
        {
            var db = fixture.OpenContext();
            await db.Database.MigrateAsync();
            db.NguoiDungs.AddRange(
                User("QL_TEST", "QuanLy"), User("KHO_TEST", "NhanVienKho"),
                User("KHO2_TEST", "NhanVienKho"), User("BAN_TEST", "NhanVienBanHang"));
            db.DonViTinhs.AddRange(
                new DonViTinh { MaDVT = "DVT_TEST", TenDVT = "Chiếc", ChoPhepSoLe = false },
                new DonViTinh { MaDVT = "DVT_LE", TenDVT = "Chỉ", ChoPhepSoLe = true });
            db.LoaiSanPhams.AddRange(
                new LoaiSanPham { MaLoaiSP = "LSP_TEST", TenLoaiSP = "Nhẫn test", MaDVT = "DVT_TEST", PhanTramLoiNhuan = .10m },
                new LoaiSanPham { MaLoaiSP = "LSP_LE", TenLoaiSP = "Vàng test", MaDVT = "DVT_LE", PhanTramLoiNhuan = .10m });
            db.SanPhams.AddRange(
                new SanPham { MaSP = ProductCode, TenSP = "Nhẫn test", MaLoaiSP = "LSP_TEST", DonGiaMua = 0, SoLuongTon = 0 },
                new SanPham { MaSP = DecimalProductCode, TenSP = "Vàng test", MaLoaiSP = "LSP_LE", DonGiaMua = 0, SoLuongTon = 0 });
            db.NhaCungCaps.Add(new NhaCungCap { MaNCC = SupplierCode, TenNCC = "NCC test" });
            await db.SaveChangesAsync();
            return fixture;
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }
    }

    private static NguoiDung User(string code, string role) => new()
    {
        MaNV = code, TenNV = code, VaiTro = role, TenDangNhap = code,
        MatKhau = "TEST_FIXTURE_NOT_A_LOGIN_CREDENTIAL", TinhTrang = "Đang làm việc"
    };

    public ApplicationDbContext OpenContext()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString).Options);
        _contexts.Add(db);
        return db;
    }

    public FakeCurrentUserAccessor Actor(UserRole role, string? id = null) => new(
        ActorContext.ForRole(id ?? (role switch
        {
            UserRole.Manager => "QL_TEST",
            UserRole.WarehouseStaff => "KHO_TEST",
            UserRole.SalesStaff => "BAN_TEST",
            _ => ""
        }), "Test", role));

    public PurchaseService Purchases(UserRole role = UserRole.WarehouseStaff, string? id = null)
    {
        var db = OpenContext();
        return new PurchaseService(db, new PeriodLockChecker(db), Actor(role, id), Clock);
    }

    public SaleService Sales(UserRole role = UserRole.SalesStaff)
    {
        var db = OpenContext();
        return new SaleService(db, new PeriodLockChecker(db), Actor(role), Clock);
    }

    public ProductService Products()
    {
        var db = OpenContext();
        return new ProductService(db, Actor(UserRole.Manager), Clock);
    }

    public async Task ReceiveAsync(decimal quantity, decimal price = 100.01m, string? product = null)
    {
        var code = ValidationHelpers.CreateVoucherCode("PM");
        var created = await Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = code, SupplierId = SupplierCode,
            Lines = [new() { ProductId = product ?? ProductCode, Quantity = quantity, UnitPrice = price }]
        });
        Assert.True(created.Succeeded, created.Message);
        var approved = await Purchases(UserRole.Manager).ApproveAsync(code);
        Assert.True(approved.Succeeded, approved.Message);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
            await context.DisposeAsync();
        TestDatabaseGuard.RequireOwnedDatabase(ConnectionString, DatabaseName);
        await using var cleanup = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(ConnectionString).Options);
        await cleanup.Database.EnsureDeletedAsync();
    }
}
