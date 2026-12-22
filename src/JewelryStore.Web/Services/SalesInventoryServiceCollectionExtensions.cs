using System.Text.Json.Serialization;
using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using JewelryStore.Web.Services.Purchases;
using JewelryStore.Web.Services.Reports;
using JewelryStore.Web.Services.Sales;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Services;

public static class SalesInventoryServiceCollectionExtensions
{
    public static IServiceCollection AddSalesInventoryBackend(this IServiceCollection services)
    {
        // ApplicationDbContext được đăng ký một lần tại Program; dùng cùng schema/migrations đã chốt.
        services.AddHttpContextAccessor();
        services.Configure<JsonOptions>(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        });
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentUserAccessor, HttpContextCurrentUserAccessor>();
        services.AddScoped<IPeriodLockChecker, PeriodLockChecker>();
        services.AddScoped<BackendAccessFilter>();
        services.AddScoped<IUnitService, UnitService>();
        services.AddScoped<IProductTypeService, ProductTypeService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<ISalesInventoryReportService, SalesInventoryReportService>();
        return services;
    }
}
