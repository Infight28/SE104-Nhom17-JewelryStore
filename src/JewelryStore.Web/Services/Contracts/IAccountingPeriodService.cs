using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IAccountingPeriodService
{
    Task<AccountingPeriodDto> GetPeriodAsync(int year, int month, CancellationToken ct = default);
    Task<bool> IsDateLockedAsync(DateOnly date, CancellationToken ct = default);
    Task<ServiceOperationResult<AccountingPeriodDto>> ChangeStatusAsync(
        ActorContext actor,
        ChangePeriodStatusRequest request,
        CancellationToken ct = default);
}
