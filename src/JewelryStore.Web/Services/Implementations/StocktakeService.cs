using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Contracts;

namespace JewelryStore.Web.Services.Implementations;

public sealed class StocktakeService(
    IStocktakeRepository stocktakeRepository,
    IStockLookupProvider stockLookupProvider,
    IAccountingPeriodService periodService,
    IUnitOfWork unitOfWork) : IStocktakeService
{
    public Task<IReadOnlyList<StockAsOfDto>> GetStockAsOfDateAsync(
        DateOnly stocktakeDate,
        CancellationToken ct = default) =>
        stockLookupProvider.GetStockAsOfDateAsync(stocktakeDate, ct);

    public async Task<IReadOnlyList<StocktakeDto>> SearchAsync(
        StocktakeFilterRequest filter,
        CancellationToken ct = default)
    {
        var all = await stocktakeRepository.GetAllAsync(ct);
        IEnumerable<StocktakeDto> query = all;

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var kw = filter.Query.Trim();
            query = query.Where(s =>
                s.VoucherId.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                s.CreatorName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                (s.Note?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrWhiteSpace(filter.ApprovalStatus))
        {
            query = query.Where(s => string.Equals(s.ApprovalStatus, filter.ApprovalStatus, StringComparison.Ordinal));
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(s => s.StocktakeDate >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(s => s.StocktakeDate <= filter.ToDate.Value);
        }

        return query
            .OrderByDescending(s => s.StocktakeDate)
            .ThenByDescending(s => s.VoucherId, StringComparer.Ordinal)
            .ToList();
    }

    public Task<StocktakeDto?> GetByIdAsync(string voucherId, CancellationToken ct = default) =>
        stocktakeRepository.GetByIdAsync(voucherId, ct);

    public async Task<ServiceOperationResult<StocktakeDto>> CreateAsync(
        ActorContext actor,
        CreateStocktakeRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.StocktakeCreate))
        {
            return ServiceOperationResult<StocktakeDto>.Fail(
                "Bạn không có quyền lập phiếu kiểm kê kho (chỉ Nhân viên kho được cấp quyền).");
        }

        if (await periodService.IsDateLockedAsync(request.StocktakeDate, ct))
        {
            return ServiceOperationResult<StocktakeDto>.Fail(
                $"Kỳ kế toán {request.StocktakeDate.Month:D2}/{request.StocktakeDate.Year} đã khóa, không thể lập phiếu kiểm kê.");
        }

        if (request.Lines is null || request.Lines.Count == 0)
        {
            return ServiceOperationResult<StocktakeDto>.Fail(
                "Phiếu kiểm kê phải có ít nhất 1 sản phẩm.");
        }

        var stockSnapshot = await stockLookupProvider.GetStockAsOfDateAsync(request.StocktakeDate, ct);
        var stockByProductId = stockSnapshot.ToDictionary(s => s.ProductId, StringComparer.OrdinalIgnoreCase);

        var seenProducts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lines = new List<StocktakeLineDto>(request.Lines.Count);

        for (var i = 0; i < request.Lines.Count; i++)
        {
            var item = request.Lines[i];
            var lineNo = i + 1;

            if (string.IsNullOrWhiteSpace(item.ProductId) || !stockByProductId.TryGetValue(item.ProductId, out var product))
            {
                return ServiceOperationResult<StocktakeDto>.Fail(
                    $"Dòng {lineNo}: Không tìm thấy sản phẩm '{item.ProductId}' trong dữ liệu tồn kho.");
            }

            if (!seenProducts.Add(product.ProductId))
            {
                return ServiceOperationResult<StocktakeDto>.Fail(
                    $"Sản phẩm '{product.ProductName}' bị trùng lặp trong phiếu kiểm kê.");
            }

            if (item.ActualQuantity < 0m)
            {
                return ServiceOperationResult<StocktakeDto>.Fail(
                    $"Dòng {lineNo} ({product.ProductName}): Tồn thực tế không được âm.");
            }

            if (!product.AllowDecimal && item.ActualQuantity != Math.Truncate(item.ActualQuantity))
            {
                return ServiceOperationResult<StocktakeDto>.Fail(
                    $"Dòng {lineNo} ({product.ProductName}): Đơn vị tính '{product.UnitName}' chỉ chấp nhận số lượng nguyên.");
            }

            var diff = Math.Round(item.ActualQuantity - product.SystemQuantity, 3, MidpointRounding.AwayFromZero);
            if (diff != 0m && string.IsNullOrWhiteSpace(item.Reason))
            {
                return ServiceOperationResult<StocktakeDto>.Fail(
                    $"Dòng {lineNo} ({product.ProductName}): Chênh lệch {diff:+0.###;-0.###;0} bắt buộc phải ghi rõ lý do chênh lệch (QĐ12).");
            }

            lines.Add(new StocktakeLineDto
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                CategoryName = product.CategoryName,
                UnitName = product.UnitName,
                AllowDecimal = product.AllowDecimal,
                SystemQuantity = product.SystemQuantity,
                ActualQuantity = item.ActualQuantity,
                Reason = item.Reason?.Trim() ?? string.Empty
            });
        }

        var voucherId = await stocktakeRepository.GenerateNextVoucherIdAsync(ct);
        var stocktake = new StocktakeDto
        {
            VoucherId = voucherId,
            StocktakeDate = request.StocktakeDate,
            CreatorId = actor.EmployeeId,
            CreatorName = actor.FullName,
            Note = request.Note?.Trim(),
            ApprovalStatus = VoucherApprovalStatuses.Pending,
            Lines = lines
        };

        await stocktakeRepository.AddAsync(stocktake, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult<StocktakeDto>.Success(
            stocktake,
            $"Đã lập phiếu kiểm kê {stocktake.VoucherId} (chờ quản lý xác nhận).",
            stocktake.VoucherId);
    }

    public async Task<ServiceOperationResult> ApproveAsync(
        ActorContext actor,
        string voucherId,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.VoucherApprove))
        {
            return ServiceOperationResult.Fail("Bạn không có quyền duyệt phiếu kiểm kê.");
        }

        var stocktake = await stocktakeRepository.GetByIdAsync(voucherId, ct);
        if (stocktake is null)
        {
            return ServiceOperationResult.Fail("Không tìm thấy phiếu kiểm kê.");
        }

        if (stocktake.ApprovalStatus != VoucherApprovalStatuses.Pending)
        {
            return ServiceOperationResult.Fail("Chỉ có thể xác nhận phiếu kiểm kê đang ở trạng thái 'Chờ duyệt'.");
        }

        if (string.Equals(stocktake.CreatorId, actor.EmployeeId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceOperationResult.Fail("Người xác nhận phiếu kiểm kê phải khác người lập phiếu.");
        }

        if (await periodService.IsDateLockedAsync(stocktake.StocktakeDate, ct))
        {
            return ServiceOperationResult.Fail("Không thể duyệt phiếu kiểm kê thuộc kỳ kế toán đã khóa.");
        }

        // QĐ12: Xác nhận phiếu kiểm kê chỉ lưu phục vụ tra cứu/báo cáo, KHÔNG tự động thay đổi tồn kho hệ thống.
        stocktake.ApprovalStatus = VoucherApprovalStatuses.Approved;
        stocktake.ApproverId = actor.EmployeeId;
        stocktake.ApproverName = actor.FullName;
        stocktake.ApprovedAt = DateTime.Now;
        stocktake.RejectReason = null;

        await stocktakeRepository.UpdateAsync(stocktake, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult.Success(
            $"Đã xác nhận phiếu kiểm kê {stocktake.VoucherId} (tồn kho hệ thống được giữ nguyên theo QĐ12).",
            stocktake.VoucherId);
    }

    public async Task<ServiceOperationResult> RejectAsync(
        ActorContext actor,
        string voucherId,
        string reason,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.VoucherApprove))
        {
            return ServiceOperationResult.Fail("Bạn không có quyền từ chối phiếu kiểm kê.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return ServiceOperationResult.Fail("Từ chối phiếu kiểm kê bắt buộc phải nhập lý do.");
        }

        var stocktake = await stocktakeRepository.GetByIdAsync(voucherId, ct);
        if (stocktake is null)
        {
            return ServiceOperationResult.Fail("Không tìm thấy phiếu kiểm kê.");
        }

        if (stocktake.ApprovalStatus != VoucherApprovalStatuses.Pending)
        {
            return ServiceOperationResult.Fail("Chỉ có thể từ chối phiếu kiểm kê đang ở trạng thái 'Chờ duyệt'.");
        }

        if (string.Equals(stocktake.CreatorId, actor.EmployeeId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceOperationResult.Fail("Người từ chối phiếu kiểm kê phải khác người lập phiếu.");
        }

        if (await periodService.IsDateLockedAsync(stocktake.StocktakeDate, ct))
        {
            return ServiceOperationResult.Fail("Không thể từ chối phiếu kiểm kê thuộc kỳ kế toán đã khóa.");
        }

        stocktake.ApprovalStatus = VoucherApprovalStatuses.Rejected;
        stocktake.ApproverId = actor.EmployeeId;
        stocktake.ApproverName = actor.FullName;
        stocktake.ApprovedAt = DateTime.Now;
        stocktake.RejectReason = reason.Trim();

        await stocktakeRepository.UpdateAsync(stocktake, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult.Success(
            $"Đã từ chối phiếu kiểm kê {stocktake.VoucherId}.",
            stocktake.VoucherId);
    }
}
