using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IAccountingPeriodService
{
    Task<ServiceResult<AccountingPeriodDto>> GetPeriodAsync(int year, int month, CancellationToken cancellationToken = default);
    Task<ServiceResult<AccountingPeriodDto>> ChangeStatusAsync(ChangePeriodStatusRequest request, CancellationToken cancellationToken = default);
}
