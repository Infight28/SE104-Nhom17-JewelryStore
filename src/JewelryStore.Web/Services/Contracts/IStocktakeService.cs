using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Services.Contracts;

public interface IStocktakeService
{
    Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<IReadOnlyList<StocktakeDto>>> SearchAsync(StocktakeFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> GetByIdAsync(string code, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> CreateAsync(CreateStocktakeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> UpdateAsync(string code, UpdateStocktakeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> ConfirmAsync(string code, CancellationToken cancellationToken = default);
    Task<ServiceResult<StocktakeDto>> RejectAsync(string code, RejectStocktakeRequest request, CancellationToken cancellationToken = default);
    /// <summary>Theo mã sản phẩm: chênh lệch của lần kiểm kê đã xác nhận gần nhất trước <paramref name="before"/>; bỏ qua sản phẩm lần đó đã khớp.</summary>
    Task<ServiceResult<IReadOnlyDictionary<string, PreviousDifferenceDto>>> GetPreviousDifferencesAsync(DateTime? before = null, CancellationToken cancellationToken = default);
}
