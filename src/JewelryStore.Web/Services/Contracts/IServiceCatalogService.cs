using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IServiceCatalogService
{
    Task<ServiceResult<IReadOnlyList<ServiceTypeDto>>> SearchAsync(ServiceTypeFilterRequest? filter = null, CancellationToken ct = default);
    Task<ServiceResult<ServiceTypeDto>> GetByIdAsync(string id, CancellationToken ct = default);
    Task<ServiceResult<ServiceTypeDto>> CreateAsync(CreateServiceTypeRequest request, CancellationToken ct = default);
    Task<ServiceResult<ServiceTypeDto>> UpdateAsync(string id, UpdateServiceTypeRequest request, CancellationToken ct = default);
    Task<ServiceResult> DeleteAsync(string id, CancellationToken ct = default);
    Task<ServiceResult<ServiceSettingsDto>> GetSettingsAsync(CancellationToken ct = default);
    Task<ServiceResult<ServiceSettingsDto>> UpdateSettingsAsync(UpdateServiceSettingsRequest request, CancellationToken ct = default);
}
