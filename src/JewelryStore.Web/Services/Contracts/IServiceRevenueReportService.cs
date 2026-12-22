using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IServiceRevenueReportService
{
    Task<ServiceResult<ServiceRevenueReportDto>> GetMonthlyReportAsync(string? yearMonth = null, CancellationToken cancellationToken = default);
}
