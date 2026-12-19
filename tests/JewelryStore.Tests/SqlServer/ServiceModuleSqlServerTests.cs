using JewelryStore.Tests.Fakes;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services;
using JewelryStore.Web.Services.Contracts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace JewelryStore.Tests.SqlServer;

/// <summary>Chỉ chạy khi có biến môi trường TEST_SQLSERVER_CONNECTION (ví dụ LocalDB), ngược lại báo Skipped.</summary>
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(SqlServerDatabaseFixture.ServerConnection))
        {
            Skip = "Đặt TEST_SQLSERVER_CONNECTION để chạy test trên SQL Server thật.";
        }
    }
}

/// <summary>
/// Tạo lại database test riêng một lần cho cả lớp test, đăng ký DI đúng như Program.cs (AddServiceModuleBackend)
/// và seed dữ liệu mẫu của module Mua/Bán (sản phẩm, sổ kho, kỳ 11-12/2026).
/// </summary>
public sealed class SqlServerDatabaseFixture : IAsyncLifetime
{
    // Luôn ép tên database riêng (không bao giờ xóa nhầm DB dev/demo), mỗi lần chạy một tên mới và xóa khi xong:
    // file .mdf sót lại từ lần chạy trước (ví dụ LocalDB của tài khoản/tiến trình khác) không chặn được lần sau.
    private static readonly string TestDatabaseName = $"JewelryStore_SE104_ServiceModuleTests_{Guid.NewGuid():N}";

    public static string? ServerConnection => Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION");

    public ServiceProvider Services { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(ServerConnection))
        {
            return;
        }

        var connectionString = new SqlConnectionStringBuilder(ServerConnection) { InitialCatalog = TestDatabaseName }.ConnectionString;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connectionString })
            .Build();

        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration);
        services.AddServiceModuleBackend(configuration);
        Services = services.BuildServiceProvider();

        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ServiceModuleDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
        await SalesInventoryDbSeeder.SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        if (Services is not null)
        {
            await using (var scope = Services.CreateAsyncScope())
            {
                await scope.ServiceProvider.GetRequiredService<ServiceModuleDbContext>().Database.EnsureDeletedAsync();
            }

            await Services.DisposeAsync();
        }
    }
}

// Mỗi test dùng một tháng riêng (01..04/2027) để báo cáo/khóa kỳ không ảnh hưởng lẫn nhau.
public sealed class ServiceModuleSqlServerTests(SqlServerDatabaseFixture fixture) : IClassFixture<SqlServerDatabaseFixture>
{
    // Mỗi lần gọi = một scope mới (như một HTTP request) để chắc chắn dữ liệu đã nằm trong SQL Server.
    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    private Task<ServiceOperationResult<ServiceOrderDto>> CreateOrderAsync(DateOnly date, params ServiceOrderLineRequest[] lines) =>
        InScope(sp => sp.GetRequiredService<IServiceOrderService>().CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = date,
            CustomerName = "Trần Thị Bình",
            CustomerPhone = "0912 333 444",
            PaymentMethod = PaymentMethods.Cash,
            Lines = [.. lines]
        }));

    [SqlServerFact]
    public async Task ServiceOrder_FullFlow_PersistsPaymentsStatusesAndRevenue()
    {
        var date = new DateOnly(2027, 1, 10);
        var created = await CreateOrderAsync(date,
            new() { ServiceTypeId = "DV001", Quantity = 2, PrepaidAmount = 50_000m, DeliveryDate = date.AddDays(2) },                    // 100.000
            new() { ServiceTypeId = "DV003", ExtraCost = 50_000m, Quantity = 1, PrepaidAmount = 100_000m, DeliveryDate = date.AddDays(3) }); // 150.000
        Assert.True(created.Ok, created.Message);
        var id = created.ResourceId!;

        var selfApprove = await InScope(sp => sp.GetRequiredService<IServiceOrderService>().ApproveAsync(TestActors.SalesStaff, id));
        Assert.False(selfApprove.Ok);
        var approve = await InScope(sp => sp.GetRequiredService<IServiceOrderService>().ApproveAsync(TestActors.Manager, id));
        Assert.True(approve.Ok, approve.Message);

        Task<ServiceOperationResult<ServicePaymentDto>> Collect(int? lineId, decimal amount) =>
            InScope(sp => sp.GetRequiredService<IServicePaymentService>().CollectPaymentAsync(TestActors.SalesStaff, new CollectServicePaymentRequest
            {
                ServiceVoucherId = id,
                ServiceLineId = lineId,
                PaymentDate = date.AddDays(1),
                Amount = amount,
                PaymentMethod = PaymentMethods.BankTransfer
            }));

        var additional = await Collect(2, 20_000m);
        Assert.True(additional.Ok, additional.Message);
        Assert.Equal(PaymentKinds.Additional, additional.Data!.PaymentKind);
        Assert.False((await Collect(null, 80_001m)).Ok); // còn lại 80.000, không được thu vượt
        var remaining = await Collect(null, 80_000m);
        Assert.Equal(PaymentKinds.Remaining, remaining.Data!.PaymentKind);

        foreach (var lineId in new[] { 1, 2 })
        {
            var delivered = await InScope(sp => sp.GetRequiredService<IServiceOrderService>().DeliverLineAsync(
                TestActors.SalesStaff, new DeliverServiceLineRequest { VoucherId = id, LineId = lineId, ActionDate = date.AddDays(3) }));
            Assert.True(delivered.Ok, delivered.Message);
        }

        Assert.Equal(ServiceProgressStatuses.Completed,
            (await InScope(sp => sp.GetRequiredService<IServiceOrderService>().GetByIdAsync(id)))!.ProgressStatus);

        var reverted = await InScope(sp => sp.GetRequiredService<IServiceOrderService>().RevertLineStatusAsync(
            TestActors.Manager, new RevertServiceLineRequest { VoucherId = id, LineId = 1, ActionDate = date.AddDays(4), Reason = "Khách trả lại để đánh bóng lần 2" }));
        Assert.True(reverted.Ok, reverted.Message);

        var order = (await InScope(sp => sp.GetRequiredService<IServiceOrderService>().GetByIdAsync(id)))!;
        Assert.Equal("0912333444", order.CustomerPhone);
        Assert.Equal(250_000m, order.TotalAmount);
        Assert.Equal(250_000m, order.TotalCollected);
        Assert.Equal(0m, order.TotalRemaining);
        Assert.Equal(ServiceProgressStatuses.InProgress, order.ProgressStatus);
        Assert.Equal(ServiceLineStatuses.NotDelivered, order.Lines[0].LineStatus);
        Assert.Equal("Khách trả lại để đánh bóng lần 2", order.Lines[0].StatusRevertReason);
        Assert.Equal(ServiceLineStatuses.Delivered, order.Lines[1].LineStatus);

        var history = await InScope(sp => sp.GetRequiredService<IServicePaymentService>().GetByServiceVoucherIdAsync(id));
        Assert.Equal([PaymentKinds.Prepayment, PaymentKinds.Additional, PaymentKinds.Remaining], history.Select(p => p.PaymentKind));
        Assert.Equal([150_000m, 20_000m, 80_000m], history.Select(p => p.Amount));
        Assert.Equal([null, 2, null], history.Select(p => p.ServiceLineId));

        var report = await InScope(sp => sp.GetRequiredService<IServiceRevenueReportService>()
            .GetReportAsync(TestActors.Manager, ServiceRevenueReportRequest.ForMonth(2027, 1)));
        Assert.True(report.Ok, report.Message);
        Assert.Equal(250_000m, report.Data!.TotalCollectedRevenue);
        Assert.Equal(250_000m, report.Data.ApprovedOrderValue);
        Assert.Equal(2, report.Data.DailyBreakdown.Count); // ngày lập (trả trước) + ngày thu thêm
    }

    [SqlServerFact]
    public async Task UpdateThenCancel_RewritesLinesAndVoidsPaymentsInDatabase()
    {
        var date = new DateOnly(2027, 2, 5);
        var created = await CreateOrderAsync(date,
            new() { ServiceTypeId = "DV001", Quantity = 1, PrepaidAmount = 25_000m, DeliveryDate = date },
            new() { ServiceTypeId = "DV002", Quantity = 1, PrepaidAmount = 15_000m, DeliveryDate = date });
        Assert.True(created.Ok, created.Message);
        var id = created.ResourceId!;

        var updated = await InScope(sp => sp.GetRequiredService<IServiceOrderService>().UpdateAsync(TestActors.SalesStaff, new UpdateServiceOrderRequest
        {
            VoucherId = id,
            VoucherDate = date,
            CustomerName = "Trần Thị Bình",
            CustomerPhone = "0912333444",
            PaymentMethod = PaymentMethods.Cash,
            Lines = [new() { ServiceTypeId = "DV005", ExtraCost = 30_000m, Quantity = 1, PrepaidAmount = 75_000m, DeliveryDate = date.AddDays(1) }]
        }));
        Assert.True(updated.Ok, updated.Message);

        var afterUpdate = (await InScope(sp => sp.GetRequiredService<IServiceOrderService>().GetByIdAsync(id)))!;
        Assert.Single(afterUpdate.Lines);
        Assert.Equal(150_000m, afterUpdate.TotalAmount);
        var prepay = Assert.Single(await InScope(sp => sp.GetRequiredService<IServicePaymentService>().GetByServiceVoucherIdAsync(id)));
        Assert.Equal(75_000m, prepay.Amount);

        Assert.False((await InScope(sp => sp.GetRequiredService<IServiceOrderService>().CancelAsync(TestActors.SalesStaff, id, " "))).Ok);
        var cancelled = await InScope(sp => sp.GetRequiredService<IServiceOrderService>().CancelAsync(TestActors.SalesStaff, id, "Khách đổi ý"));
        Assert.True(cancelled.Ok, cancelled.Message);

        Assert.Equal(VoucherApprovalStatuses.Cancelled,
            (await InScope(sp => sp.GetRequiredService<IServiceOrderService>().GetByIdAsync(id)))!.ApprovalStatus);
        Assert.All(await InScope(sp => sp.GetRequiredService<IServicePaymentService>().GetByServiceVoucherIdAsync(id)),
            p => Assert.True(p.IsCancelled));

        var report = (await InScope(sp => sp.GetRequiredService<IServiceRevenueReportService>()
            .GetReportAsync(TestActors.Manager, ServiceRevenueReportRequest.ForMonth(2027, 2)))).Data!;
        Assert.Equal(0m, report.TotalCollectedRevenue);
        Assert.Equal(1, report.StatusBreakdown.Single(s => s.Status == VoucherApprovalStatuses.Cancelled).VoucherCount);
    }

    [SqlServerFact]
    public async Task Stocktake_UsesStockAsOfDate_AndApprovalKeepsSystemStock()
    {
        var date = new DateOnly(2026, 12, 19);
        var stock = await InScope(sp => sp.GetRequiredService<IStocktakeService>().GetStockAsOfDateAsync(date));
        var gold = stock.Single(s => s.ProductId == "SP001");
        var silverRing = stock.Single(s => s.ProductId == "SP018");
        Assert.True(gold.AllowDecimal);
        Assert.False(silverRing.AllowDecimal);
        Assert.NotEmpty(gold.CategoryName);

        Task<decimal> CurrentStock(string code) =>
            InScope(sp => sp.GetRequiredService<ServiceModuleDbContext>().Products.Where(p => p.Code == code).Select(p => p.CurrentStock).SingleAsync());
        var goldStockBefore = await CurrentStock("SP001");

        CreateStocktakeRequest Request(string reason) => new()
        {
            StocktakeDate = date,
            Note = "Kiểm kê cuối tuần",
            Lines =
            [
                new() { ProductId = "SP001", ActualQuantity = gold.SystemQuantity - 0.5m, Reason = reason },
                new() { ProductId = "SP018", ActualQuantity = silverRing.SystemQuantity }
            ]
        };

        Assert.False((await InScope(sp => sp.GetRequiredService<IStocktakeService>().CreateAsync(TestActors.WarehouseStaff, Request("")))).Ok);
        Assert.False((await InScope(sp => sp.GetRequiredService<IStocktakeService>().CreateAsync(TestActors.ManagerWithForgedCreatePerm, Request("Hao hụt")))).Ok);

        var created = await InScope(sp => sp.GetRequiredService<IStocktakeService>().CreateAsync(TestActors.WarehouseStaff, Request("Hao hụt khi đánh bóng")));
        Assert.True(created.Ok, created.Message);
        var approved = await InScope(sp => sp.GetRequiredService<IStocktakeService>().ApproveAsync(TestActors.Manager, created.ResourceId!));
        Assert.True(approved.Ok, approved.Message);

        var saved = (await InScope(sp => sp.GetRequiredService<IStocktakeService>().GetByIdAsync(created.ResourceId!)))!;
        Assert.Equal(VoucherApprovalStatuses.Approved, saved.ApprovalStatus);
        Assert.Equal(-0.5m, saved.Lines.Single(l => l.ProductId == "SP001").Difference);
        Assert.Equal("Hao hụt khi đánh bóng", saved.Lines.Single(l => l.ProductId == "SP001").Reason);
        Assert.Equal(1, saved.DiffCount);

        // QĐ12: duyệt kiểm kê không ghi đè tồn kho hệ thống.
        Assert.Equal(goldStockBefore, await CurrentStock("SP001"));
    }

    [SqlServerFact]
    public async Task PeriodLock_WritesSharedTableAndLog_BlocksVouchers_ReopenNeedsReason()
    {
        var date = new DateOnly(2027, 3, 5);
        Task<ServiceOperationResult<AccountingPeriodDto>> Change(string target, string? reason = null) =>
            InScope(sp => sp.GetRequiredService<IAccountingPeriodService>().ChangeStatusAsync(TestActors.Manager,
                new ChangePeriodStatusRequest { Year = 2027, Month = 3, TargetStatus = target, Reason = reason }));

        Assert.True((await Change(AccountingPeriodStatuses.Locked)).Ok);

        // Bảng AccountingPeriods dùng chung: PeriodLockChecker của module Mua/Bán đọc đúng dòng này.
        var row = await InScope(sp => sp.GetRequiredService<ServiceModuleDbContext>().AccountingPeriods.SingleAsync(p => p.YearMonth == "2027-03"));
        Assert.Equal(AccountingPeriodStatus.Locked, row.Status);

        var blocked = await CreateOrderAsync(date,
            new ServiceOrderLineRequest { ServiceTypeId = "DV002", Quantity = 1, PrepaidAmount = 15_000m, DeliveryDate = date });
        Assert.False(blocked.Ok);

        Assert.False((await Change(AccountingPeriodStatuses.Closed)).Ok);
        Assert.False((await Change(AccountingPeriodStatuses.Open)).Ok);
        Assert.True((await Change(AccountingPeriodStatuses.Open, "Bổ sung phiếu dịch vụ sót")).Ok);

        var period = await InScope(sp => sp.GetRequiredService<IAccountingPeriodService>().GetPeriodAsync(2027, 3));
        Assert.Equal(AccountingPeriodStatuses.Open, period.Status);
        Assert.Equal("Bổ sung phiếu dịch vụ sót", period.Reason);
        Assert.Equal(TestActors.Manager.FullName, period.UpdatedByName);

        var logs = await InScope(sp => sp.GetRequiredService<ServiceModuleDbContext>().AccountingPeriodLogs
            .Where(l => l.YearMonth == "2027-03").OrderBy(l => l.Id).ToListAsync());
        Assert.Equal([AccountingPeriodStatus.Locked, AccountingPeriodStatus.Open], logs.Select(l => l.ToStatus));

        Assert.True((await CreateOrderAsync(date,
            new ServiceOrderLineRequest { ServiceTypeId = "DV002", Quantity = 1, PrepaidAmount = 15_000m, DeliveryDate = date })).Ok);
    }

    [SqlServerFact]
    public async Task CheckConstraints_RejectInvalidRows_AndNothingIsSaved()
    {
        var date = new DateOnly(2027, 4, 2);
        var created = await CreateOrderAsync(date,
            new ServiceOrderLineRequest { ServiceTypeId = "DV001", Quantity = 1, PrepaidAmount = 25_000m, DeliveryDate = date });
        Assert.True(created.Ok, created.Message);

        // Thu vượt thành tiền dòng (50.000) bị CHECK chặn.
        await Assert.ThrowsAsync<DbUpdateException>(() => InScope(async sp =>
        {
            var db = sp.GetRequiredService<ServiceModuleDbContext>();
            var line = await db.ServiceOrderLines.SingleAsync(l => l.ServiceOrder.VoucherCode == created.ResourceId);
            line.CollectedAmount = 50_001m;
            return await db.SaveChangesAsync();
        }));

        // Phiếu thu 0 đồng bị CHECK chặn.
        await Assert.ThrowsAsync<DbUpdateException>(() => InScope(async sp =>
        {
            var db = sp.GetRequiredService<ServiceModuleDbContext>();
            var order = await db.ServiceOrders.SingleAsync(o => o.VoucherCode == created.ResourceId);
            db.ServicePayments.Add(new ServicePayment
            {
                PaymentCode = "PT9999", ServiceOrder = order, PaymentDate = date, Amount = 0m,
                PaymentKind = PaymentKinds.Additional, PaymentMethod = PaymentMethods.Cash,
                CollectorId = "NV002", CollectorName = "Trần Thảo Vy"
            });
            return await db.SaveChangesAsync();
        }));

        var order = (await InScope(sp => sp.GetRequiredService<IServiceOrderService>().GetByIdAsync(created.ResourceId!)))!;
        Assert.Equal(25_000m, order.TotalCollected);
        Assert.Single(await InScope(sp => sp.GetRequiredService<IServicePaymentService>().GetByServiceVoucherIdAsync(created.ResourceId!)));
    }
}
