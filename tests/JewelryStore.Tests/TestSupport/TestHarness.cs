using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Approvals;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using JewelryStore.Web.Services.Purchases;
using JewelryStore.Web.Services.Reports;
using JewelryStore.Web.Services.Sales;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Tests.TestSupport;

public sealed class FakeCurrentUserAccessor : ICurrentUserAccessor
{
    public ActorContext Current { get; set; } = ActorContext.ForRole("NV001", "Nguyễn Minh Quân", UserRole.Manager);

    public ActorContext GetCurrentUser() => Current;

    public void UseManager() => Current = ActorContext.ForRole("NV001", "Nguyễn Minh Quân", UserRole.Manager);
    public void UseSalesStaff() => Current = ActorContext.ForRole("NV002", "Trần Thảo Vy", UserRole.SalesStaff);
    public void UseWarehouseStaff() => Current = ActorContext.ForRole("NV003", "Lê Quốc Huy", UserRole.WarehouseStaff);
}

public sealed class FixedClock : IClock
{
    public DateOnly Today { get; set; } = new(2026, 12, 19);
    public DateTime UtcNow { get; set; } = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);
}

/// <summary>
/// Tạo CSDL quan hệ thật (SQLite in-memory mặc định để test FK, UNIQUE, CHECK, Transaction nhanh;
/// có thể test thẳng trên SQL Server bằng biến môi trường TEST_SQLSERVER_CONNECTION).
/// </summary>
public sealed class SalesInventoryTestContext : IAsyncDisposable
{
    private readonly SqliteConnection? _sqliteConnection;

    public SalesInventoryDbContext Db { get; }
    public FakeCurrentUserAccessor CurrentUser { get; } = new();
    public FixedClock Clock { get; } = new();

    public IPeriodLockChecker PeriodLockChecker { get; }
    public IUnitService UnitService { get; }
    public IProductTypeService ProductTypeService { get; }
    public IProductService ProductService { get; }
    public ISupplierService SupplierService { get; }
    public ICustomerService CustomerService { get; }
    public IInventoryService InventoryService { get; }
    public IPurchaseService PurchaseService { get; }
    public ISaleService SaleService { get; }
    public IVoucherApprovalService ApprovalService { get; }
    public ISalesInventoryReportService ReportService { get; }

    private SalesInventoryTestContext(SalesInventoryDbContext db, SqliteConnection? sqliteConnection)
    {
        Db = db;
        _sqliteConnection = sqliteConnection;

        PeriodLockChecker = new PeriodLockChecker(db);
        UnitService = new UnitService(db, CurrentUser, Clock);
        ProductTypeService = new ProductTypeService(db, CurrentUser, Clock);
        ProductService = new ProductService(db, CurrentUser, Clock);
        SupplierService = new SupplierService(db, CurrentUser, Clock);
        CustomerService = new CustomerService(db, CurrentUser, Clock);
        InventoryService = new InventoryService(db, Clock);
        PurchaseService = new PurchaseService(db, InventoryService, PeriodLockChecker, CurrentUser, Clock);
        SaleService = new SaleService(db, InventoryService, PeriodLockChecker, CurrentUser, Clock);
        ApprovalService = new VoucherApprovalService(db, PurchaseService, SaleService, CurrentUser);
        ReportService = new SalesInventoryReportService(db, PeriodLockChecker, CurrentUser);
    }

    public static async Task<SalesInventoryTestContext> CreateAsync(bool seedDemo = false)
    {
        var sqlServerConn = Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION");
        SalesInventoryDbContext db;
        SqliteConnection? sqlite = null;

        if (!string.IsNullOrWhiteSpace(sqlServerConn))
        {
            var options = new DbContextOptionsBuilder<SalesInventoryDbContext>()
                .UseSqlServer(sqlServerConn)
                .Options;
            db = new SalesInventoryDbContext(options);
            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();
        }
        else
        {
            sqlite = new SqliteConnection("DataSource=:memory:");
            await sqlite.OpenAsync();
            var options = new DbContextOptionsBuilder<SalesInventoryDbContext>()
                .UseSqlite(sqlite)
                .Options;
            db = new SalesInventoryDbContext(options);
            await db.Database.EnsureCreatedAsync();
        }

        if (seedDemo)
        {
            await SalesInventoryDbSeeder.SeedAsync(db);
        }

        return new SalesInventoryTestContext(db, sqlite);
    }

    public async Task<(Unit DecimalUnit, Unit IntegerUnit, ProductType GoldType, ProductType RingType, Product GoldProduct, Product RingProduct, Supplier Supplier, Customer Customer)> SeedMinimalAsync()
    {
        var decUnit = new Unit { Code = "DVT01", Name = "Chỉ", AllowDecimal = true, IsActive = true };
        var intUnit = new Unit { Code = "DVT02", Name = "Chiếc", AllowDecimal = false, IsActive = true };
        Db.Units.AddRange(decUnit, intUnit);
        await Db.SaveChangesAsync();

        var goldType = new ProductType { Code = "LSP01", Name = "Vàng miếng (Chỉ)", UnitId = decUnit.Id, ProfitMarginPercent = 10m, IsActive = true };
        var ringType = new ProductType { Code = "LSP02", Name = "Nhẫn trang sức", UnitId = intUnit.Id, ProfitMarginPercent = 20m, IsActive = true };
        Db.ProductTypes.AddRange(goldType, ringType);
        await Db.SaveChangesAsync();

        var goldProduct = new Product
        {
            Code = "SP001",
            Name = "Vàng miếng SJC 999.9 (1 chỉ)",
            ProductTypeId = goldType.Id,
            PurchasePrice = 8_000_000m,
            OpeningStock = 10m,
            CurrentStock = 10m,
            IsActive = true
        };
        var ringProduct = new Product
        {
            Code = "SP002",
            Name = "Nhẫn Kim Tiền 18K",
            ProductTypeId = ringType.Id,
            PurchasePrice = 5_000_000m,
            OpeningStock = 5m,
            CurrentStock = 5m,
            IsActive = true
        };
        Db.Products.AddRange(goldProduct, ringProduct);

        var supplier = new Supplier
        {
            Code = "NCC001",
            Name = "Công ty Vàng bạc Kim Phát",
            Address = "12 Trần Hưng Đạo, Q.5, TP.HCM",
            Phone = "02838551234",
            NormalizedPhone = "02838551234",
            IsActive = true
        };
        var customer = new Customer
        {
            Code = "KH0001",
            Name = "Nguyễn Văn An",
            Phone = "0901 111 222",
            NormalizedPhone = "0901111222",
            IsActive = true
        };
        Db.Suppliers.Add(supplier);
        Db.Customers.Add(customer);
        await Db.SaveChangesAsync();

        return (decUnit, intUnit, goldType, ringType, goldProduct, ringProduct, supplier, customer);
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        if (_sqliteConnection is not null)
        {
            await _sqliteConnection.DisposeAsync();
        }
    }
}
