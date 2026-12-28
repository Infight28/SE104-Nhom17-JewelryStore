using JewelryStore.Web.Controllers.Api;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Implementations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;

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
        // Lỗi đọc/kiểm tra đầu vào dùng cùng dạng với lỗi do service trả về. Chỉ cho API của module này (Controllers.Api); module khác giữ dạng mặc định.
        services.PostConfigure<ApiBehaviorOptions>(options =>
        {
            var defaultFactory = options.InvalidModelStateResponseFactory;
            options.InvalidModelStateResponseFactory = context =>
                (context.ActionDescriptor as ControllerActionDescriptor)?.ControllerTypeInfo.Namespace == typeof(ServiceOrdersApiController).Namespace
                    ? new BadRequestObjectResult(new
                    {
                        succeeded = false,
                        message = "Dữ liệu gửi lên thiếu hoặc sai định dạng.",
                        errors = context.ModelState.SelectMany(x => x.Value!.Errors.Select(e => $"{x.Key}: {e.ErrorMessage}"))
                    })
                    : defaultFactory(context);
        });
        return services;
    }
}
