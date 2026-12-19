using System.Text.Json.Serialization;
using JewelryStore.Web.Data;
using JewelryStore.Web.Services.Approvals;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using JewelryStore.Web.Services.Purchases;
using JewelryStore.Web.Services.Reports;
using JewelryStore.Web.Services.Sales;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services;

public static class SalesInventoryServiceCollectionExtensions
{
    /// <summary>
    /// Đăng ký trọn bộ DbContext (SQL Server) và Services cho module Danh mục, Mua/Bán, Tồn kho, Duyệt chứng từ & Báo cáo.
    /// Chuỗi kết nối lấy từ User Secrets hoặc biến môi trường ConnectionStrings__DefaultConnection (không lưu mật khẩu trong Git).
    /// </summary>
    public static IServiceCollection AddSalesInventoryBackend(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\mssqllocaldb;Database=JewelryStore_SE104_Dev;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddHttpContextAccessor();

        services.Configure<JsonOptions>(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        services.AddDbContext<SalesInventoryDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<ISalesInventoryDbContext>(sp =>
            sp.GetRequiredService<SalesInventoryDbContext>());

        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentUserAccessor, HttpContextCurrentUserAccessor>();
        services.AddScoped<IPeriodLockChecker, PeriodLockChecker>();

        // Catalog & Customers
        services.AddScoped<IUnitService, UnitService>();
        services.AddScoped<IProductTypeService, ProductTypeService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<ICustomerService, CustomerService>();

        // Inventory, Purchases, Sales, Approvals, Reports
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<IVoucherApprovalService, VoucherApprovalService>();
        services.AddScoped<ISalesInventoryReportService, SalesInventoryReportService>();

        return services;
    }
}
