using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IServiceRevenueReportService
{
    Task<ServiceOperationResult<ServiceRevenueReportDto>> GetReportAsync(
        ActorContext actor,
        ServiceRevenueReportRequest request,
        CancellationToken ct = default);
}
