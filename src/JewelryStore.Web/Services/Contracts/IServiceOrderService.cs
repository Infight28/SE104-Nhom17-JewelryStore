using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IServiceOrderService
{
    Task<IReadOnlyList<ServiceOrderDto>> SearchAsync(ServiceOrderFilterRequest filter, CancellationToken ct = default);
    Task<ServiceOrderDto?> GetByIdAsync(string voucherId, CancellationToken ct = default);

    Task<ServiceOperationResult<ServiceOrderDto>> CreateAsync(
        ActorContext actor,
        CreateServiceOrderRequest request,
        CancellationToken ct = default);

    Task<ServiceOperationResult<ServiceOrderDto>> UpdateAsync(
        ActorContext actor,
        UpdateServiceOrderRequest request,
        CancellationToken ct = default);

    Task<ServiceOperationResult> CancelAsync(
        ActorContext actor,
        string voucherId,
        string reason,
        CancellationToken ct = default);

    Task<ServiceOperationResult> ApproveAsync(
        ActorContext actor,
        string voucherId,
        CancellationToken ct = default);

    Task<ServiceOperationResult> RejectAsync(
        ActorContext actor,
        string voucherId,
        string reason,
        CancellationToken ct = default);

    Task<ServiceOperationResult<ServiceOrderDto>> DeliverLineAsync(
        ActorContext actor,
        DeliverServiceLineRequest request,
        CancellationToken ct = default);

    Task<ServiceOperationResult<ServiceOrderDto>> RevertLineStatusAsync(
        ActorContext actor,
        RevertServiceLineRequest request,
        CancellationToken ct = default);
}
