using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IStocktakeService
{
    Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<IReadOnlyList<StocktakeDto>>> SearchAsync(StocktakeFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> GetByIdAsync(string code, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> CreateAsync(CreateStocktakeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> ConfirmAsync(string code, CancellationToken cancellationToken = default);
}
