using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Purchases;

public interface IPurchaseService
{
    Task<ServiceResult<IReadOnlyList<PurchaseReceiptDto>>> SearchAsync(PurchaseFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> CreateAsync(CreatePurchaseReceiptRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> UpdateAsync(int id, UpdatePurchaseReceiptRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> CancelAsync(int id, CancelVoucherRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> SubmitForApprovalAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> ApproveAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> RejectAsync(int id, RejectVoucherRequest request, CancellationToken cancellationToken = default);
}

public sealed class PurchaseService : IPurchaseService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly IInventoryService _inventory;
    private readonly IPeriodLockChecker _periodLock;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public PurchaseService(
        ISalesInventoryDbContext db,
        IInventoryService inventory,
        IPeriodLockChecker periodLock,
        ICurrentUserAccessor currentUser,
        IClock clock)
    {
        _db = db;
        _inventory = inventory;
        _periodLock = periodLock;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ServiceResult<IReadOnlyList<PurchaseReceiptDto>>> SearchAsync(
        PurchaseFilterRequest? filter = null,
        CancellationToken cancellationToken = default)
    {
        if (filter?.FromDate is not null && filter.ToDate is not null && filter.FromDate > filter.ToDate)
        {
            return ServiceResult<IReadOnlyList<PurchaseReceiptDto>>.Validation("Từ ngày không được lớn hơn Đến ngày.");
        }

        var query = _db.PurchaseReceipts
            .AsNoTracking()
            .Include(r => r.Supplier)
            .Include(r => r.Lines)
            .AsQueryable();

        if (filter is not null)
        {
            if (filter.FromDate.HasValue)
            {
                query = query.Where(r => r.ReceiptDate >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(r => r.ReceiptDate <= filter.ToDate.Value);
            }

            if (filter.Status.HasValue)
            {
                query = query.Where(r => r.Status == filter.Status.Value);
            }

            if (filter.SupplierId.HasValue)
            {
                query = query.Where(r => r.SupplierId == filter.SupplierId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.Trim().ToLower();
                var digits = ValidationHelpers.NormalizePhone(filter.Keyword);
                query = query.Where(r =>
                    r.VoucherCode.ToLower().Contains(kw) ||
                    r.Supplier.Code.ToLower().Contains(kw) ||
                    r.Supplier.Name.ToLower().Contains(kw) ||
                    r.Supplier.Phone.ToLower().Contains(kw) ||
                    r.CreatedByName.ToLower().Contains(kw) ||
                    (!string.IsNullOrEmpty(digits) && r.Supplier.NormalizedPhone.Contains(digits)));
            }
        }

        var receipts = await query
            .OrderByDescending(r => r.ReceiptDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

        if (filter?.MinTotal is not null)
        {
            receipts = receipts.Where(r => r.TotalAmount >= filter.MinTotal.Value).ToList();
        }

        return ServiceResult<IReadOnlyList<PurchaseReceiptDto>>.Ok(receipts.Select(MapToDto).ToList());
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var receipt = await _db.PurchaseReceipts
            .AsNoTracking()
            .Include(r => r.Supplier)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        return receipt is null
            ? ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.")
            : ServiceResult<PurchaseReceiptDto>.Ok(MapToDto(receipt));
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> CreateAsync(
        CreatePurchaseReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreatePurchase)
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden(
                actor.Role == UserRole.Manager
                    ? "Quản lý chỉ được Xem và Duyệt phiếu, không được lập hoặc chỉnh sửa phiếu mua hàng."
                    : "Chỉ Nhân viên kho (hoặc tài khoản được cấp quyền) mới được lập phiếu mua hàng.");
        }

        var validation = await ValidateReceiptInputAsync(request.ReceiptDate, request.SupplierId, request.Lines, cancellationToken);
        if (!validation.Succeeded)
        {
            return ServiceResult<PurchaseReceiptDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());
        }

        var (supplier, productsById) = validation.Data;
        var existingCodes = await _db.PurchaseReceipts.Select(r => r.VoucherCode).ToListAsync(cancellationToken);
        var now = _clock.UtcNow;
        var initialStatus = request.SubmitForApproval ? VoucherStatus.PendingApproval : VoucherStatus.Draft;

        var receipt = new PurchaseReceipt
        {
            VoucherCode = ValidationHelpers.GenerateNextCode("PM", existingCodes, 4),
            ReceiptDate = request.ReceiptDate,
            SupplierId = supplier.Id,
            Supplier = supplier,
            Note = request.Note?.Trim(),
            Status = initialStatus,
            CreatedBy = actor.UserId,
            CreatedByName = actor.FullName,
            CreatedAt = now,
            SubmittedAt = request.SubmitForApproval ? now : null
        };

        BuildLinesAndTotal(receipt, request.Lines, productsById);

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        _db.PurchaseReceipts.Add(receipt);
        await _db.SaveChangesAsync(cancellationToken);

        if (initialStatus == VoucherStatus.PendingApproval)
        {
            var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (l.Quantity, l.UnitPrice));
            var stockResult = await _inventory.ApplyStockDeltasAsync(
                deltas,
                receipt.ReceiptDate,
                VoucherKind.Purchase,
                receipt.Id,
                receipt.VoucherCode,
                StockMovementType.PurchaseIn,
                actor.UserId,
                "Nhập kho từ phiếu mua hàng gửi duyệt",
                cancellationToken);

            if (!stockResult.Succeeded)
            {
                await tx.RollbackAsync(cancellationToken);
                return ServiceResult<PurchaseReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
            }

            foreach (var line in receipt.Lines)
            {
                productsById[line.ProductId].PurchasePrice = line.UnitPrice;
            }
        }

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Purchase,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = request.SubmitForApproval ? "Lập & gửi duyệt phiếu mua" : "Lưu nháp phiếu mua",
            FromStatus = null,
            ToStatus = initialStatus,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<PurchaseReceiptDto>.Ok(
            MapToDto(receipt),
            request.SubmitForApproval
                ? $"Đã lập phiếu mua {receipt.VoucherCode} và gửi Quản lý duyệt."
                : $"Đã lưu nháp phiếu mua {receipt.VoucherCode}.");
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> UpdateAsync(
        int id,
        UpdatePurchaseReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreatePurchase)
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden(
                actor.Role == UserRole.Manager
                    ? "Quản lý không được chỉnh sửa nội dung phiếu mua hàng."
                    : "Chỉ Nhân viên kho mới được chỉnh sửa phiếu mua hàng.");
        }

        var receipt = await _db.PurchaseReceipts
            .Include(r => r.Supplier)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.");
        }

        if (receipt.Status is not (VoucherStatus.Draft or VoucherStatus.PendingApproval))
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict($"Chỉ được sửa phiếu mua ở trạng thái Nháp hoặc Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể chỉnh sửa.");
        }

        var validation = await ValidateReceiptInputAsync(request.ReceiptDate, request.SupplierId, request.Lines, cancellationToken);
        if (!validation.Succeeded)
        {
            return ServiceResult<PurchaseReceiptDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());
        }

        var (supplier, productsById) = validation.Data;
        var oldQuantities = receipt.Lines.ToDictionary(l => l.ProductId, l => (l.Quantity, l.UnitPrice));

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (receipt.Status == VoucherStatus.PendingApproval)
        {
            // Kiểm tra và áp dụng phần chênh lệch tồn kho (chặn âm tồn nếu giảm/xóa dòng đã bán ra)
            var newQuantities = request.Lines.ToDictionary(
                l => l.ProductId,
                l => (ValidationHelpers.RoundQuantity(l.Quantity), ValidationHelpers.RoundMoney(l.UnitPrice)));

            var allProductIds = oldQuantities.Keys.Union(newQuantities.Keys).ToList();
            var deltas = new Dictionary<int, (decimal Delta, decimal UnitPrice)>();
            foreach (var pid in allProductIds)
            {
                var oldQty = oldQuantities.TryGetValue(pid, out var o) ? o.Quantity : 0m;
                var newQty = newQuantities.TryGetValue(pid, out var n) ? n.Item1 : 0m;
                var unitPrice = newQuantities.TryGetValue(pid, out var np) ? np.Item2 : o.UnitPrice;
                var delta = ValidationHelpers.RoundQuantity(newQty - oldQty);
                if (delta != 0m)
                {
                    deltas[pid] = (delta, unitPrice);
                }
            }

            var stockResult = await _inventory.ApplyStockDeltasAsync(
                deltas,
                request.ReceiptDate,
                VoucherKind.Purchase,
                receipt.Id,
                receipt.VoucherCode,
                StockMovementType.PurchaseEditAdjustment,
                actor.UserId,
                "Điều chỉnh tồn kho khi sửa phiếu mua hàng",
                cancellationToken);

            if (!stockResult.Succeeded)
            {
                await tx.RollbackAsync(cancellationToken);
                return ServiceResult<PurchaseReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
            }

            foreach (var reqLine in request.Lines)
            {
                productsById[reqLine.ProductId].PurchasePrice = ValidationHelpers.RoundMoney(reqLine.UnitPrice);
            }
        }

        var now = _clock.UtcNow;
        receipt.ReceiptDate = request.ReceiptDate;
        receipt.SupplierId = supplier.Id;
        receipt.Supplier = supplier;
        receipt.Note = request.Note?.Trim();
        receipt.UpdatedBy = actor.UserId;
        receipt.UpdatedAt = now;

        _db.PurchaseReceiptLines.RemoveRange(receipt.Lines);
        receipt.Lines.Clear();
        await _db.SaveChangesAsync(cancellationToken);

        BuildLinesAndTotal(receipt, request.Lines, productsById);

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Purchase,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Sửa phiếu mua hàng",
            FromStatus = receipt.Status,
            ToStatus = receipt.Status,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<PurchaseReceiptDto>.Ok(MapToDto(receipt), $"Đã cập nhật phiếu mua {receipt.VoucherCode}.");
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> CancelAsync(
        int id,
        CancelVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreatePurchase)
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden(
                actor.Role == UserRole.Manager
                    ? "Quản lý không được hủy trực tiếp phiếu mua; vui lòng sử dụng chức năng Từ chối phiếu."
                    : "Chỉ Nhân viên kho mới được hủy phiếu mua hàng.");
        }

        var reason = (request.Reason ?? string.Empty).Trim();
        if (reason.Length < 4)
        {
            return ServiceResult<PurchaseReceiptDto>.Validation("Lý do hủy phiếu là bắt buộc (tối thiểu 4 ký tự).");
        }

        var receipt = await _db.PurchaseReceipts
            .Include(r => r.Supplier)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.");
        }

        if (receipt.Status is not (VoucherStatus.Draft or VoucherStatus.PendingApproval))
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict($"Chỉ được hủy phiếu mua khi đang ở trạng thái Nháp hoặc Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể hủy.");
        }

        var prevStatus = receipt.Status;
        var now = _clock.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (prevStatus == VoucherStatus.PendingApproval)
        {
            var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (-l.Quantity, l.UnitPrice));
            var stockResult = await _inventory.ApplyStockDeltasAsync(
                deltas,
                receipt.ReceiptDate,
                VoucherKind.Purchase,
                receipt.Id,
                receipt.VoucherCode,
                StockMovementType.PurchaseReversal,
                actor.UserId,
                $"Đảo tồn kho do hủy phiếu mua: {reason}",
                cancellationToken);

            if (!stockResult.Succeeded)
            {
                await tx.RollbackAsync(cancellationToken);
                return ServiceResult<PurchaseReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
            }
        }

        receipt.Status = VoucherStatus.Cancelled;
        receipt.CancelledBy = actor.UserId;
        receipt.CancelledByName = actor.FullName;
        receipt.CancelledAt = now;
        receipt.CancelReason = reason;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Purchase,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Hủy phiếu mua hàng",
            FromStatus = prevStatus,
            ToStatus = VoucherStatus.Cancelled,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            Reason = reason,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<PurchaseReceiptDto>.Ok(MapToDto(receipt), $"Đã hủy phiếu mua {receipt.VoucherCode}.");
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> SubmitForApprovalAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreatePurchase)
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Chỉ Nhân viên kho mới được gửi duyệt phiếu mua hàng.");
        }

        var receipt = await _db.PurchaseReceipts
            .Include(r => r.Supplier)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.");
        }

        if (receipt.Status != VoucherStatus.Draft)
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict($"Chỉ phiếu mua ở trạng thái Nháp mới có thể gửi duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (receipt.Lines.Count == 0)
        {
            return ServiceResult<PurchaseReceiptDto>.Validation("Phiếu mua phải có ít nhất 1 dòng chi tiết trước khi gửi duyệt.");
        }

        if (receipt.ReceiptDate > _clock.Today)
        {
            return ServiceResult<PurchaseReceiptDto>.Validation("Ngày lập phiếu không được vượt quá ngày hiện tại.");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán đã KHÓA — không thể gửi duyệt chứng từ trong kỳ này.");
        }

        var now = _clock.UtcNow;
        var productIds = receipt.Lines.Select(l => l.ProductId).ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (l.Quantity, l.UnitPrice));
        var stockResult = await _inventory.ApplyStockDeltasAsync(
            deltas,
            receipt.ReceiptDate,
            VoucherKind.Purchase,
            receipt.Id,
            receipt.VoucherCode,
            StockMovementType.PurchaseIn,
            actor.UserId,
            "Nhập kho khi gửi duyệt phiếu mua hàng",
            cancellationToken);

        if (!stockResult.Succeeded)
        {
            await tx.RollbackAsync(cancellationToken);
            return ServiceResult<PurchaseReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
        }

        foreach (var line in receipt.Lines)
        {
            if (products.TryGetValue(line.ProductId, out var product))
            {
                product.PurchasePrice = line.UnitPrice;
            }
        }

        receipt.Status = VoucherStatus.PendingApproval;
        receipt.SubmittedAt = now;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Purchase,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Gửi duyệt phiếu mua hàng",
            FromStatus = VoucherStatus.Draft,
            ToStatus = VoucherStatus.PendingApproval,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<PurchaseReceiptDto>.Ok(MapToDto(receipt), $"Đã gửi phiếu mua {receipt.VoucherCode} chờ Quản lý duyệt.");
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> ApproveAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanApproveVouchers)
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Chỉ Quản lý hoặc người được cấp quyền duyệt mới được duyệt phiếu mua hàng.");
        }

        var receipt = await _db.PurchaseReceipts
            .Include(r => r.Supplier)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.");
        }

        if (receipt.Status != VoucherStatus.PendingApproval)
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict($"Chỉ được duyệt phiếu đang ở trạng thái Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (string.Equals(receipt.CreatedBy, actor.UserId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Người duyệt phải khác người lập phiếu để đảm bảo quy trách nhiệm.");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể duyệt.");
        }

        var now = _clock.UtcNow;
        receipt.Status = VoucherStatus.Approved;
        receipt.ApprovedBy = actor.UserId;
        receipt.ApprovedByName = actor.FullName;
        receipt.ApprovedAt = now;
        receipt.RejectReason = null;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Purchase,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Duyệt phiếu mua hàng",
            FromStatus = VoucherStatus.PendingApproval,
            ToStatus = VoucherStatus.Approved,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<PurchaseReceiptDto>.Ok(MapToDto(receipt), $"Đã duyệt phiếu mua {receipt.VoucherCode}.");
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> RejectAsync(
        int id,
        RejectVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanApproveVouchers)
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Chỉ Quản lý hoặc người được cấp quyền duyệt mới được từ chối phiếu mua hàng.");
        }

        var reason = (request.Reason ?? string.Empty).Trim();
        if (reason.Length < 4)
        {
            return ServiceResult<PurchaseReceiptDto>.Validation("Lý do từ chối là bắt buộc (tối thiểu 4 ký tự).");
        }

        var receipt = await _db.PurchaseReceipts
            .Include(r => r.Supplier)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.");
        }

        if (receipt.Status != VoucherStatus.PendingApproval)
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict($"Chỉ được từ chối phiếu đang ở trạng thái Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (string.Equals(receipt.CreatedBy, actor.UserId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Người duyệt/từ chối phải khác người lập phiếu.");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể từ chối.");
        }

        var now = _clock.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (-l.Quantity, l.UnitPrice));
        var stockResult = await _inventory.ApplyStockDeltasAsync(
            deltas,
            receipt.ReceiptDate,
            VoucherKind.Purchase,
            receipt.Id,
            receipt.VoucherCode,
            StockMovementType.PurchaseReversal,
            actor.UserId,
            $"Đảo tồn kho do Quản lý từ chối phiếu mua: {reason}",
            cancellationToken);

        if (!stockResult.Succeeded)
        {
            await tx.RollbackAsync(cancellationToken);
            return ServiceResult<PurchaseReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
        }

        receipt.Status = VoucherStatus.Rejected;
        receipt.ApprovedBy = actor.UserId;
        receipt.ApprovedByName = actor.FullName;
        receipt.ApprovedAt = now;
        receipt.RejectReason = reason;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Purchase,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Từ chối phiếu mua hàng",
            FromStatus = VoucherStatus.PendingApproval,
            ToStatus = VoucherStatus.Rejected,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            Reason = reason,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<PurchaseReceiptDto>.Ok(MapToDto(receipt), $"Đã từ chối phiếu mua {receipt.VoucherCode}.");
    }

    private async Task<ServiceResult<(Supplier Supplier, Dictionary<int, Product> Products)>> ValidateReceiptInputAsync(
        DateOnly receiptDate,
        int supplierId,
        IReadOnlyList<PurchaseReceiptLineRequest>? lines,
        CancellationToken cancellationToken)
    {
        if (receiptDate == default || receiptDate > _clock.Today)
        {
            return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation("Ngày lập phiếu không hợp lệ hoặc vượt quá ngày hiện tại.");
        }

        if (await _periodLock.IsDateLockedAsync(receiptDate, cancellationToken))
        {
            return ServiceResult<(Supplier, Dictionary<int, Product>)>.Conflict($"Kỳ kế toán tháng {receiptDate:MM/yyyy} đã KHÓA — không thể lập hoặc sửa phiếu mua hàng.");
        }

        var supplier = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == supplierId && s.IsActive, cancellationToken);
        if (supplier is null)
        {
            return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation("Nhà cung cấp không tồn tại hoặc đã ngừng hợp tác.");
        }

        if (lines is null || lines.Count == 0)
        {
            return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation("Phiếu mua hàng phải có ít nhất 1 dòng sản phẩm.");
        }

        var dupProduct = lines.GroupBy(l => l.ProductId).FirstOrDefault(g => g.Count() > 1);
        if (dupProduct is not null)
        {
            return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation("Không được trùng sản phẩm trong cùng một phiếu mua; hãy gộp vào cùng một dòng.");
        }

        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Include(p => p.ProductType)
                .ThenInclude(pt => pt.Unit)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!products.TryGetValue(line.ProductId, out var product) || !product.IsActive)
            {
                return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation($"Dòng {i + 1}: Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.");
            }

            if (line.Quantity <= 0m)
            {
                return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation($"Dòng {i + 1} ({product.Name}): Số lượng phải lớn hơn 0.");
            }

            if (!ValidationHelpers.IsQuantityValidForUnit(line.Quantity, product.ProductType.Unit.AllowDecimal))
            {
                return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation(
                    $"Dòng {i + 1} ({product.Name}): Đơn vị tính '{product.ProductType.Unit.Name}' chỉ cho phép nhập số nguyên (hoặc tối đa 3 chữ số thập phân nếu đơn vị cho phép lẻ).");
            }

            if (line.UnitPrice <= 0m)
            {
                return ServiceResult<(Supplier, Dictionary<int, Product>)>.Validation($"Dòng {i + 1} ({product.Name}): Đơn giá mua phải lớn hơn 0.");
            }
        }

        return ServiceResult<(Supplier, Dictionary<int, Product>)>.Ok((supplier, products));
    }

    private static void BuildLinesAndTotal(
        PurchaseReceipt receipt,
        IReadOnlyList<PurchaseReceiptLineRequest> lineRequests,
        IReadOnlyDictionary<int, Product> productsById)
    {
        decimal total = 0m;
        foreach (var req in lineRequests)
        {
            var product = productsById[req.ProductId];
            var qty = ValidationHelpers.RoundQuantity(req.Quantity);
            var price = ValidationHelpers.RoundMoney(req.UnitPrice);
            var lineTotal = ValidationHelpers.RoundMoney(qty * price);
            total += lineTotal;

            receipt.Lines.Add(new PurchaseReceiptLine
            {
                ProductId = product.Id,
                ProductCodeSnapshot = product.Code,
                ProductNameSnapshot = product.Name,
                ProductTypeNameSnapshot = product.ProductType.Name,
                UnitNameSnapshot = product.ProductType.Unit.Name,
                AllowDecimalSnapshot = product.ProductType.Unit.AllowDecimal,
                Quantity = qty,
                UnitPrice = price,
                LineTotal = lineTotal
            });
        }

        receipt.TotalAmount = ValidationHelpers.RoundMoney(total);
    }

    internal static PurchaseReceiptDto MapToDto(PurchaseReceipt r) => new(
        r.Id,
        r.VoucherCode,
        r.ReceiptDate,
        r.SupplierId,
        r.Supplier.Code,
        r.Supplier.Name,
        r.Supplier.Phone,
        r.Note,
        r.Status,
        r.Status.ToVietnameseLabel(),
        r.TotalAmount,
        r.CreatedBy,
        r.CreatedByName,
        r.CreatedAt,
        r.SubmittedAt,
        r.ApprovedBy,
        r.ApprovedByName,
        r.ApprovedAt,
        r.RejectReason,
        r.CancelledBy,
        r.CancelledByName,
        r.CancelledAt,
        r.CancelReason,
        r.Lines.Select(l => new PurchaseReceiptLineDto(
            l.Id,
            l.ProductId,
            l.ProductCodeSnapshot,
            l.ProductNameSnapshot,
            l.ProductTypeNameSnapshot,
            l.UnitNameSnapshot,
            l.AllowDecimalSnapshot,
            l.Quantity,
            l.UnitPrice,
            l.LineTotal)).ToList());
}
