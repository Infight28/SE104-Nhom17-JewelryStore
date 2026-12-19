using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IServicePaymentService
{
    Task<IReadOnlyList<ServicePaymentDto>> GetByServiceVoucherIdAsync(
        string serviceVoucherId,
        CancellationToken ct = default);

    Task<ServiceOperationResult<ServicePaymentDto>> CollectPaymentAsync(
        ActorContext actor,
        CollectServicePaymentRequest request,
        CancellationToken ct = default);
}
