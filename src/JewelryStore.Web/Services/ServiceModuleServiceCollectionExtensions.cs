using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Implementations;

namespace JewelryStore.Web.Services;

public static class ServiceModuleServiceCollectionExtensions
{
    public static IServiceCollection AddServiceModuleBackend(this IServiceCollection services)
    {
        // DbContext, actor, clock và bộ kiểm tra kỳ được đăng ký chung ở AddSalesInventoryBackend.
        services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
        services.AddScoped<IServiceOrderService, ServiceOrderService>();
        services.AddScoped<IServicePaymentService, ServicePaymentService>();
        services.AddScoped<IStocktakeService, StocktakeService>();
        services.AddScoped<IAccountingPeriodService, AccountingPeriodService>();
        services.AddScoped<IServiceRevenueReportService, ServiceRevenueReportService>();
        return services;
    }
}
