using JewelryStore.Web.Data;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Implementations;
using JewelryStore.Web.Services.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JewelryStore.Web.Services;

public static class ServiceModuleServiceCollectionExtensions
{
    /// <summary>
    /// Đăng ký module Dịch vụ, Thu tiền, Kiểm kê & Khóa kỳ trên SQL Server.
    /// Chuỗi kết nối: User Secrets / biến môi trường ConnectionStrings__DefaultConnection (không lưu mật khẩu trong Git);
    /// mặc định LocalDB giống module Mua/Bán để hai module dùng chung một database.
    /// </summary>
    public static IServiceCollection AddServiceModuleBackend(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\mssqllocaldb;Database=JewelryStore_SE104_Dev;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddHttpContextAccessor();
        services.AddSingleton(new DbContextOptionsBuilder<SalesInventoryDbContext>().UseSqlServer(connectionString).Options);
        services.AddScoped<ServiceModuleDbContext>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ServiceModuleDbContext>());

        // TryAdd: phần dùng chung với module Mua/Bán, nếu AddSalesInventoryBackend đã đăng ký thì giữ bản đó.
        services.TryAddScoped<ISalesInventoryDbContext>(sp => sp.GetRequiredService<ServiceModuleDbContext>());
        services.TryAddSingleton<IClock, SystemClock>();
        services.TryAddScoped<ICurrentUserAccessor, HttpContextCurrentUserAccessor>();
        services.TryAddScoped<IInventoryService, InventoryService>();

        services.AddScoped<IServiceOrderRepository, EfServiceOrderRepository>();
        services.AddScoped<IServicePaymentRepository, EfServicePaymentRepository>();
        services.AddScoped<IStocktakeRepository, EfStocktakeRepository>();
        services.AddScoped<IAccountingPeriodRepository, EfAccountingPeriodRepository>();
        services.AddScoped<IServiceCatalogProvider, EfServiceCatalogProvider>();
        services.AddScoped<IStockLookupProvider, InventoryStockLookupProvider>();

        services.AddScoped<IAccountingPeriodService, AccountingPeriodService>();
        services.AddScoped<IServiceOrderService, ServiceOrderService>();
        services.AddScoped<IServicePaymentService, ServicePaymentService>();
        services.AddScoped<IStocktakeService, StocktakeService>();
        services.AddScoped<IServiceRevenueReportService, ServiceRevenueReportService>();

        return services;
    }
}
