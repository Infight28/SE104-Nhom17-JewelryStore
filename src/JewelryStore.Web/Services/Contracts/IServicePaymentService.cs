using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IServicePaymentService
{
    Task<ServiceResult<IReadOnlyList<ServicePaymentDto>>> GetByServiceVoucherIdAsync(string voucherId, CancellationToken ct = default);
    Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken ct = default);
    Task<ServiceResult<ServicePaymentDto>> CollectPaymentAsync(CollectServicePaymentRequest request, CancellationToken ct = default);
}
