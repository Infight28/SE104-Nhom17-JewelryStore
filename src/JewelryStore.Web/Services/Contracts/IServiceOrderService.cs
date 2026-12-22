using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IServiceOrderService
{
    Task<ServiceResult<IReadOnlyList<ServiceOrderDto>>> SearchAsync(ServiceOrderFilterRequest? filter = null, CancellationToken ct = default);
    Task<ServiceResult<ServiceOrderDto>> GetByIdAsync(string voucherId, CancellationToken ct = default);
    Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken ct = default);
    Task<ServiceResult<ServiceOrderDto>> CreateAsync(CreateServiceOrderRequest request, CancellationToken ct = default);
    Task<ServiceResult<ServiceOrderDto>> DeliverLineAsync(string voucherId, long lineId, DeliverServiceLineRequest request, CancellationToken ct = default);
    Task<ServiceResult<ServiceOrderDto>> RevertLineStatusAsync(string voucherId, long lineId, RevertServiceLineRequest request, CancellationToken ct = default);
}
