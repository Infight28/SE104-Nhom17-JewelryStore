using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Sales;

public interface ISaleService
{
    Task<ServiceResult<IReadOnlyList<SaleReceiptDto>>> SearchAsync(SaleFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> CreateAsync(CreateSaleReceiptRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> UpdateAsync(int id, UpdateSaleReceiptRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> CancelAsync(int id, CancelVoucherRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> SubmitForApprovalAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> ApproveAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> RejectAsync(int id, RejectVoucherRequest request, CancellationToken cancellationToken = default);
}

public sealed class SaleService : ISaleService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly IInventoryService _inventory;
    private readonly IPeriodLockChecker _periodLock;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public SaleService(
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

    public async Task<ServiceResult<IReadOnlyList<SaleReceiptDto>>> SearchAsync(
        SaleFilterRequest? filter = null,
        CancellationToken cancellationToken = default)
    {
        if (filter?.FromDate is not null && filter.ToDate is not null && filter.FromDate > filter.ToDate)
        {
            return ServiceResult<IReadOnlyList<SaleReceiptDto>>.Validation("Từ ngày không được lớn hơn Đến ngày.");
        }

        var query = _db.SaleReceipts
            .AsNoTracking()
            .Include(r => r.Customer)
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

            if (filter.CustomerId.HasValue)
            {
                query = query.Where(r => r.CustomerId == filter.CustomerId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.Trim().ToLower();
                var digits = ValidationHelpers.NormalizePhone(filter.Keyword);
                query = query.Where(r =>
                    r.VoucherCode.ToLower().Contains(kw) ||
                    r.CustomerNameSnapshot.ToLower().Contains(kw) ||
                    (r.CustomerPhoneSnapshot != null && r.CustomerPhoneSnapshot.ToLower().Contains(kw)) ||
                    r.CreatedByName.ToLower().Contains(kw) ||
                    (!string.IsNullOrEmpty(digits) && r.Customer != null && r.Customer.NormalizedPhone != null && r.Customer.NormalizedPhone.Contains(digits)));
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

        return ServiceResult<IReadOnlyList<SaleReceiptDto>>.Ok(receipts.Select(MapToDto).ToList());
    }

    public async Task<ServiceResult<SaleReceiptDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var receipt = await _db.SaleReceipts
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        return receipt is null
            ? ServiceResult<SaleReceiptDto>.NotFound("Không tìm thấy phiếu bán hàng.")
            : ServiceResult<SaleReceiptDto>.Ok(MapToDto(receipt));
    }

    public async Task<ServiceResult<SaleReceiptDto>> CreateAsync(
        CreateSaleReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreateSale)
        {
            return ServiceResult<SaleReceiptDto>.Forbidden(
                actor.Role == UserRole.Manager
                    ? "Quản lý chỉ được Xem và Duyệt phiếu, không được lập hoặc chỉnh sửa phiếu bán hàng."
                    : "Chỉ Nhân viên bán hàng (hoặc tài khoản được cấp quyền) mới được lập phiếu bán hàng.");
        }

        var validation = await ValidateSaleInputAsync(
            request.ReceiptDate,
            request.CustomerId,
            request.CustomerName,
            request.CustomerPhone,
            request.Lines,
            cancellationToken);
        if (!validation.Succeeded)
        {
            return ServiceResult<SaleReceiptDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());
        }

        var productsById = validation.Data!;
        var existingCodes = await _db.SaleReceipts.Select(r => r.VoucherCode).ToListAsync(cancellationToken);
        var now = _clock.UtcNow;
        var initialStatus = request.SubmitForApproval ? VoucherStatus.PendingApproval : VoucherStatus.Draft;

        var receipt = new SaleReceipt
        {
            VoucherCode = ValidationHelpers.GenerateNextCode("PB", existingCodes, 4),
            ReceiptDate = request.ReceiptDate,
            PaymentMethod = request.PaymentMethod,
            Note = request.Note?.Trim(),
            Status = initialStatus,
            CreatedBy = actor.UserId,
            CreatedByName = actor.FullName,
            CreatedAt = now,
            SubmittedAt = request.SubmitForApproval ? now : null
        };

        BuildLinesAndTotal(receipt, request.Lines, productsById);

        var paymentCheck = ValidateAndApplyPayment(receipt, request.PaymentMethod, request.ReceivedAmount);
        if (!paymentCheck.Succeeded)
        {
            return ServiceResult<SaleReceiptDto>.Fail(paymentCheck.ErrorCode, paymentCheck.Errors.ToArray());
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var customerResult = await ResolveCustomerAsync(request.CustomerId, request.CustomerName, request.CustomerPhone, cancellationToken);
        if (!customerResult.Succeeded)
        {
            await tx.RollbackAsync(cancellationToken);
            return ServiceResult<SaleReceiptDto>.Fail(customerResult.ErrorCode, customerResult.Errors.ToArray());
        }

        var (customer, customerName, customerPhone) = customerResult.Data;
        receipt.CustomerId = customer?.Id;
        receipt.Customer = customer;
        receipt.CustomerNameSnapshot = customerName;
        receipt.CustomerPhoneSnapshot = customerPhone;

        _db.SaleReceipts.Add(receipt);
        await _db.SaveChangesAsync(cancellationToken);

        if (initialStatus == VoucherStatus.PendingApproval)
        {
            var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (-l.Quantity, l.UnitPrice));
            var stockResult = await _inventory.ApplyStockDeltasAsync(
                deltas,
                receipt.ReceiptDate,
                VoucherKind.Sale,
                receipt.Id,
                receipt.VoucherCode,
                StockMovementType.SaleOut,
                actor.UserId,
                "Xuất kho bán hàng khi gửi duyệt phiếu bán",
                cancellationToken);

            if (!stockResult.Succeeded)
            {
                await tx.RollbackAsync(cancellationToken);
                return ServiceResult<SaleReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
            }
        }

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Sale,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = request.SubmitForApproval ? "Lập & gửi duyệt phiếu bán" : "Lưu nháp phiếu bán",
            FromStatus = null,
            ToStatus = initialStatus,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<SaleReceiptDto>.Ok(
            MapToDto(receipt),
            request.SubmitForApproval
                ? $"Đã lập phiếu bán {receipt.VoucherCode} và gửi Quản lý duyệt."
                : $"Đã lưu nháp phiếu bán {receipt.VoucherCode}.");
    }

    public async Task<ServiceResult<SaleReceiptDto>> UpdateAsync(
        int id,
        UpdateSaleReceiptRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreateSale)
        {
            return ServiceResult<SaleReceiptDto>.Forbidden(
                actor.Role == UserRole.Manager
                    ? "Quản lý không được chỉnh sửa nội dung phiếu bán hàng."
                    : "Chỉ Nhân viên bán hàng mới được chỉnh sửa phiếu bán hàng.");
        }

        var receipt = await _db.SaleReceipts
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<SaleReceiptDto>.NotFound("Không tìm thấy phiếu bán hàng.");
        }

        if (receipt.Status is not (VoucherStatus.Draft or VoucherStatus.PendingApproval))
        {
            return ServiceResult<SaleReceiptDto>.Conflict($"Chỉ được sửa phiếu bán ở trạng thái Nháp hoặc Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<SaleReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể chỉnh sửa.");
        }

        var validation = await ValidateSaleInputAsync(
            request.ReceiptDate,
            request.CustomerId,
            request.CustomerName,
            request.CustomerPhone,
            request.Lines,
            cancellationToken);
        if (!validation.Succeeded)
        {
            return ServiceResult<SaleReceiptDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());
        }

        var productsById = validation.Data!;
        var oldLines = receipt.Lines.ToDictionary(l => l.ProductId, l => (l.Quantity, l.UnitPrice));

        // Tính tổng tiền mới để kiểm tra thanh toán trước khi mở transaction
        decimal newTotal = 0m;
        var computedPrices = new Dictionary<int, decimal>();
        foreach (var line in request.Lines)
        {
            var product = productsById[line.ProductId];
            var unitPrice = ValidationHelpers.CalculateSellingPrice(product.PurchasePrice, product.ProductType.ProfitMarginPercent);
            computedPrices[line.ProductId] = unitPrice;
            newTotal += ValidationHelpers.RoundMoney(ValidationHelpers.RoundQuantity(line.Quantity) * unitPrice);
        }
        newTotal = ValidationHelpers.RoundMoney(newTotal);

        var tempPaymentCheck = CheckPaymentAmount(request.PaymentMethod, newTotal, request.ReceivedAmount);
        if (!tempPaymentCheck.Succeeded)
        {
            return ServiceResult<SaleReceiptDto>.Fail(tempPaymentCheck.ErrorCode, tempPaymentCheck.Errors.ToArray());
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var customerResult = await ResolveCustomerAsync(request.CustomerId, request.CustomerName, request.CustomerPhone, cancellationToken);
        if (!customerResult.Succeeded)
        {
            await tx.RollbackAsync(cancellationToken);
            return ServiceResult<SaleReceiptDto>.Fail(customerResult.ErrorCode, customerResult.Errors.ToArray());
        }

        if (receipt.Status == VoucherStatus.PendingApproval)
        {
            var newQuantities = request.Lines.ToDictionary(l => l.ProductId, l => ValidationHelpers.RoundQuantity(l.Quantity));
            var allProductIds = oldLines.Keys.Union(newQuantities.Keys).ToList();
            var deltas = new Dictionary<int, (decimal Delta, decimal UnitPrice)>();

            foreach (var pid in allProductIds)
            {
                var oldSold = oldLines.TryGetValue(pid, out var o) ? o.Quantity : 0m;
                var newSold = newQuantities.TryGetValue(pid, out var n) ? n : 0m;
                // Thay đổi tồn kho = oldSold - newSold (bán tăng -> trừ thêm; bán giảm -> hoàn lại)
                var stockDelta = ValidationHelpers.RoundQuantity(oldSold - newSold);
                var price = computedPrices.TryGetValue(pid, out var p) ? p : o.UnitPrice;
                if (stockDelta != 0m)
                {
                    deltas[pid] = (stockDelta, price);
                }
            }

            var stockResult = await _inventory.ApplyStockDeltasAsync(
                deltas,
                request.ReceiptDate,
                VoucherKind.Sale,
                receipt.Id,
                receipt.VoucherCode,
                StockMovementType.SaleEditAdjustment,
                actor.UserId,
                "Điều chỉnh tồn kho khi sửa phiếu bán hàng",
                cancellationToken);

            if (!stockResult.Succeeded)
            {
                await tx.RollbackAsync(cancellationToken);
                return ServiceResult<SaleReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
            }
        }

        var (customer, customerName, customerPhone) = customerResult.Data;
        var now = _clock.UtcNow;

        receipt.ReceiptDate = request.ReceiptDate;
        receipt.CustomerId = customer?.Id;
        receipt.Customer = customer;
        receipt.CustomerNameSnapshot = customerName;
        receipt.CustomerPhoneSnapshot = customerPhone;
        receipt.PaymentMethod = request.PaymentMethod;
        receipt.Note = request.Note?.Trim();
        receipt.UpdatedBy = actor.UserId;
        receipt.UpdatedAt = now;

        _db.SaleReceiptLines.RemoveRange(receipt.Lines);
        receipt.Lines.Clear();
        await _db.SaveChangesAsync(cancellationToken);

        BuildLinesAndTotal(receipt, request.Lines, productsById);
        ValidateAndApplyPayment(receipt, request.PaymentMethod, request.ReceivedAmount);

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Sale,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Sửa phiếu bán hàng",
            FromStatus = receipt.Status,
            ToStatus = receipt.Status,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<SaleReceiptDto>.Ok(MapToDto(receipt), $"Đã cập nhật phiếu bán {receipt.VoucherCode}.");
    }

    public async Task<ServiceResult<SaleReceiptDto>> CancelAsync(
        int id,
        CancelVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreateSale)
        {
            return ServiceResult<SaleReceiptDto>.Forbidden(
                actor.Role == UserRole.Manager
                    ? "Quản lý không được hủy trực tiếp phiếu bán; vui lòng sử dụng chức năng Từ chối phiếu."
                    : "Chỉ Nhân viên bán hàng mới được hủy phiếu bán hàng.");
        }

        var reason = (request.Reason ?? string.Empty).Trim();
        if (reason.Length < 4)
        {
            return ServiceResult<SaleReceiptDto>.Validation("Lý do hủy phiếu là bắt buộc (tối thiểu 4 ký tự).");
        }

        var receipt = await _db.SaleReceipts
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<SaleReceiptDto>.NotFound("Không tìm thấy phiếu bán hàng.");
        }

        if (receipt.Status is not (VoucherStatus.Draft or VoucherStatus.PendingApproval))
        {
            return ServiceResult<SaleReceiptDto>.Conflict($"Chỉ được hủy phiếu bán khi đang ở trạng thái Nháp hoặc Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<SaleReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể hủy.");
        }

        var prevStatus = receipt.Status;
        var now = _clock.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (prevStatus == VoucherStatus.PendingApproval)
        {
            var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (l.Quantity, l.UnitPrice));
            var stockResult = await _inventory.ApplyStockDeltasAsync(
                deltas,
                receipt.ReceiptDate,
                VoucherKind.Sale,
                receipt.Id,
                receipt.VoucherCode,
                StockMovementType.SaleReversal,
                actor.UserId,
                $"Hoàn tồn kho do hủy phiếu bán: {reason}",
                cancellationToken);

            if (!stockResult.Succeeded)
            {
                await tx.RollbackAsync(cancellationToken);
                return ServiceResult<SaleReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
            }
        }

        receipt.Status = VoucherStatus.Cancelled;
        receipt.CancelledBy = actor.UserId;
        receipt.CancelledByName = actor.FullName;
        receipt.CancelledAt = now;
        receipt.CancelReason = reason;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Sale,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Hủy phiếu bán hàng",
            FromStatus = prevStatus,
            ToStatus = VoucherStatus.Cancelled,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            Reason = reason,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<SaleReceiptDto>.Ok(MapToDto(receipt), $"Đã hủy phiếu bán {receipt.VoucherCode} và hoàn tồn kho.");
    }

    public async Task<ServiceResult<SaleReceiptDto>> SubmitForApprovalAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanCreateSale)
        {
            return ServiceResult<SaleReceiptDto>.Forbidden("Chỉ Nhân viên bán hàng mới được gửi duyệt phiếu bán hàng.");
        }

        var receipt = await _db.SaleReceipts
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<SaleReceiptDto>.NotFound("Không tìm thấy phiếu bán hàng.");
        }

        if (receipt.Status != VoucherStatus.Draft)
        {
            return ServiceResult<SaleReceiptDto>.Conflict($"Chỉ phiếu bán ở trạng thái Nháp mới có thể gửi duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (receipt.Lines.Count == 0)
        {
            return ServiceResult<SaleReceiptDto>.Validation("Phiếu bán phải có ít nhất 1 dòng sản phẩm.");
        }

        if (receipt.ReceiptDate > _clock.Today)
        {
            return ServiceResult<SaleReceiptDto>.Validation("Ngày lập phiếu không được vượt quá ngày hiện tại.");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<SaleReceiptDto>.Conflict("Kỳ kế toán đã KHÓA — không thể gửi duyệt chứng từ trong kỳ này.");
        }

        var now = _clock.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (-l.Quantity, l.UnitPrice));
        var stockResult = await _inventory.ApplyStockDeltasAsync(
            deltas,
            receipt.ReceiptDate,
            VoucherKind.Sale,
            receipt.Id,
            receipt.VoucherCode,
            StockMovementType.SaleOut,
            actor.UserId,
            "Xuất kho bán hàng khi gửi duyệt phiếu bán",
            cancellationToken);

        if (!stockResult.Succeeded)
        {
            await tx.RollbackAsync(cancellationToken);
            return ServiceResult<SaleReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
        }

        receipt.Status = VoucherStatus.PendingApproval;
        receipt.SubmittedAt = now;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Sale,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Gửi duyệt phiếu bán hàng",
            FromStatus = VoucherStatus.Draft,
            ToStatus = VoucherStatus.PendingApproval,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<SaleReceiptDto>.Ok(MapToDto(receipt), $"Đã gửi phiếu bán {receipt.VoucherCode} chờ Quản lý duyệt.");
    }

    public async Task<ServiceResult<SaleReceiptDto>> ApproveAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanApproveVouchers)
        {
            return ServiceResult<SaleReceiptDto>.Forbidden("Chỉ Quản lý hoặc người được cấp quyền duyệt mới được duyệt phiếu bán hàng.");
        }

        var receipt = await _db.SaleReceipts
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<SaleReceiptDto>.NotFound("Không tìm thấy phiếu bán hàng.");
        }

        if (receipt.Status != VoucherStatus.PendingApproval)
        {
            return ServiceResult<SaleReceiptDto>.Conflict($"Chỉ được duyệt phiếu đang ở trạng thái Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (string.Equals(receipt.CreatedBy, actor.UserId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<SaleReceiptDto>.Forbidden("Người duyệt phải khác người lập phiếu để đảm bảo quy trách nhiệm.");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<SaleReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể duyệt.");
        }

        var now = _clock.UtcNow;
        receipt.Status = VoucherStatus.Approved;
        receipt.ApprovedBy = actor.UserId;
        receipt.ApprovedByName = actor.FullName;
        receipt.ApprovedAt = now;
        receipt.RejectReason = null;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Sale,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Duyệt phiếu bán hàng",
            FromStatus = VoucherStatus.PendingApproval,
            ToStatus = VoucherStatus.Approved,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<SaleReceiptDto>.Ok(MapToDto(receipt), $"Đã duyệt phiếu bán {receipt.VoucherCode}.");
    }

    public async Task<ServiceResult<SaleReceiptDto>> RejectAsync(
        int id,
        RejectVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanApproveVouchers)
        {
            return ServiceResult<SaleReceiptDto>.Forbidden("Chỉ Quản lý hoặc người được cấp quyền duyệt mới được từ chối phiếu bán hàng.");
        }

        var reason = (request.Reason ?? string.Empty).Trim();
        if (reason.Length < 4)
        {
            return ServiceResult<SaleReceiptDto>.Validation("Lý do từ chối là bắt buộc (tối thiểu 4 ký tự).");
        }

        var receipt = await _db.SaleReceipts
            .Include(r => r.Customer)
            .Include(r => r.Lines)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (receipt is null)
        {
            return ServiceResult<SaleReceiptDto>.NotFound("Không tìm thấy phiếu bán hàng.");
        }

        if (receipt.Status != VoucherStatus.PendingApproval)
        {
            return ServiceResult<SaleReceiptDto>.Conflict($"Chỉ được từ chối phiếu đang ở trạng thái Chờ duyệt (hiện tại: {receipt.Status.ToVietnameseLabel()}).");
        }

        if (string.Equals(receipt.CreatedBy, actor.UserId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<SaleReceiptDto>.Forbidden("Người duyệt/từ chối phải khác người lập phiếu.");
        }

        if (await _periodLock.IsDateLockedAsync(receipt.ReceiptDate, cancellationToken))
        {
            return ServiceResult<SaleReceiptDto>.Conflict("Kỳ kế toán của chứng từ này đã KHÓA — không thể từ chối.");
        }

        var now = _clock.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var deltas = receipt.Lines.ToDictionary(l => l.ProductId, l => (l.Quantity, l.UnitPrice));
        var stockResult = await _inventory.ApplyStockDeltasAsync(
            deltas,
            receipt.ReceiptDate,
            VoucherKind.Sale,
            receipt.Id,
            receipt.VoucherCode,
            StockMovementType.SaleReversal,
            actor.UserId,
            $"Hoàn tồn kho do Quản lý từ chối phiếu bán: {reason}",
            cancellationToken);

        if (!stockResult.Succeeded)
        {
            await tx.RollbackAsync(cancellationToken);
            return ServiceResult<SaleReceiptDto>.Fail(stockResult.ErrorCode, stockResult.Errors.ToArray());
        }

        receipt.Status = VoucherStatus.Rejected;
        receipt.ApprovedBy = actor.UserId;
        receipt.ApprovedByName = actor.FullName;
        receipt.ApprovedAt = now;
        receipt.RejectReason = reason;

        _db.VoucherApprovalLogs.Add(new VoucherApprovalLog
        {
            VoucherKind = VoucherKind.Sale,
            VoucherId = receipt.Id,
            VoucherCode = receipt.VoucherCode,
            Action = "Từ chối phiếu bán hàng",
            FromStatus = VoucherStatus.PendingApproval,
            ToStatus = VoucherStatus.Rejected,
            ActorId = actor.UserId,
            ActorName = actor.FullName,
            Reason = reason,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ServiceResult<SaleReceiptDto>.Ok(MapToDto(receipt), $"Đã từ chối phiếu bán {receipt.VoucherCode} và hoàn tồn kho.");
    }

    private async Task<ServiceResult<Dictionary<int, Product>>> ValidateSaleInputAsync(
        DateOnly receiptDate,
        int? customerId,
        string? customerName,
        string? customerPhone,
        IReadOnlyList<SaleReceiptLineRequest>? lines,
        CancellationToken cancellationToken)
    {
        if (receiptDate == default || receiptDate > _clock.Today)
        {
            return ServiceResult<Dictionary<int, Product>>.Validation("Ngày lập phiếu không hợp lệ hoặc vượt quá ngày hiện tại.");
        }

        if (await _periodLock.IsDateLockedAsync(receiptDate, cancellationToken))
        {
            return ServiceResult<Dictionary<int, Product>>.Conflict($"Kỳ kế toán tháng {receiptDate:MM/yyyy} đã KHÓA — không thể lập hoặc sửa phiếu bán hàng.");
        }

        if (!customerId.HasValue && !string.IsNullOrWhiteSpace(customerPhone) && !ValidationHelpers.IsValidVietnamPhone(customerPhone, required: false))
        {
            return ServiceResult<Dictionary<int, Product>>.Validation("Số điện thoại khách hàng không hợp lệ (cần 10–11 chữ số Việt Nam, bắt đầu bằng 0 hoặc +84).");
        }

        if (lines is null || lines.Count == 0)
        {
            return ServiceResult<Dictionary<int, Product>>.Validation("Phiếu bán hàng phải có ít nhất 1 dòng sản phẩm.");
        }

        var dupProduct = lines.GroupBy(l => l.ProductId).FirstOrDefault(g => g.Count() > 1);
        if (dupProduct is not null)
        {
            return ServiceResult<Dictionary<int, Product>>.Validation("Không được trùng sản phẩm trong cùng một phiếu bán; hãy tăng số lượng trên cùng dòng.");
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
                return ServiceResult<Dictionary<int, Product>>.Validation($"Dòng {i + 1}: Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.");
            }

            if (line.Quantity <= 0m)
            {
                return ServiceResult<Dictionary<int, Product>>.Validation($"Dòng {i + 1} ({product.Name}): Số lượng bán phải lớn hơn 0.");
            }

            if (!ValidationHelpers.IsQuantityValidForUnit(line.Quantity, product.ProductType.Unit.AllowDecimal))
            {
                return ServiceResult<Dictionary<int, Product>>.Validation(
                    $"Dòng {i + 1} ({product.Name}): Đơn vị tính '{product.ProductType.Unit.Name}' chỉ cho phép nhập số nguyên (không nhập số thập phân).");
            }
        }

        return ServiceResult<Dictionary<int, Product>>.Ok(products);
    }

    private async Task<ServiceResult<(Customer? Customer, string SnapshotName, string? SnapshotPhone)>> ResolveCustomerAsync(
        int? customerId,
        string? customerName,
        string? customerPhone,
        CancellationToken cancellationToken)
    {
        if (customerId.HasValue)
        {
            var existing = await _db.Customers.FirstOrDefaultAsync(c => c.Id == customerId.Value && c.IsActive, cancellationToken);
            if (existing is null)
            {
                return ServiceResult<(Customer?, string, string?)>.Validation("Khách hàng được chọn không tồn tại hoặc đã ngừng hoạt động.");
            }
            return ServiceResult<(Customer?, string, string?)>.Ok((existing, existing.Name, existing.Phone));
        }

        var trimmedName = (customerName ?? string.Empty).Trim();
        var trimmedPhone = (customerPhone ?? string.Empty).Trim();

        if (!string.IsNullOrEmpty(trimmedPhone))
        {
            var normalized = ValidationHelpers.NormalizePhone(trimmedPhone);
            var existingByPhone = await _db.Customers.FirstOrDefaultAsync(c => c.NormalizedPhone == normalized, cancellationToken);
            if (existingByPhone is not null)
            {
                return ServiceResult<(Customer?, string, string?)>.Ok((existingByPhone, existingByPhone.Name, existingByPhone.Phone));
            }

            var existingCodes = await _db.Customers.Select(c => c.Code).ToListAsync(cancellationToken);
            var newCustomer = new Customer
            {
                Code = ValidationHelpers.GenerateNextCode("KH", existingCodes, 4),
                Name = string.IsNullOrEmpty(trimmedName) ? "Khách lẻ" : trimmedName,
                Phone = trimmedPhone,
                NormalizedPhone = normalized,
                IsActive = true,
                CreatedAt = _clock.UtcNow
            };
            _db.Customers.Add(newCustomer);
            await _db.SaveChangesAsync(cancellationToken);

            return ServiceResult<(Customer?, string, string?)>.Ok((newCustomer, newCustomer.Name, newCustomer.Phone));
        }

        return ServiceResult<(Customer?, string, string?)>.Ok((null, string.IsNullOrEmpty(trimmedName) ? "Khách lẻ" : trimmedName, null));
    }

    private static void BuildLinesAndTotal(
        SaleReceipt receipt,
        IReadOnlyList<SaleReceiptLineRequest> lineRequests,
        IReadOnlyDictionary<int, Product> productsById)
    {
        decimal total = 0m;
        foreach (var req in lineRequests)
        {
            var product = productsById[req.ProductId];
            var qty = ValidationHelpers.RoundQuantity(req.Quantity);
            var unitPrice = ValidationHelpers.CalculateSellingPrice(product.PurchasePrice, product.ProductType.ProfitMarginPercent);
            var lineTotal = ValidationHelpers.RoundMoney(qty * unitPrice);
            total += lineTotal;

            receipt.Lines.Add(new SaleReceiptLine
            {
                ProductId = product.Id,
                ProductCodeSnapshot = product.Code,
                ProductNameSnapshot = product.Name,
                ProductTypeNameSnapshot = product.ProductType.Name,
                UnitNameSnapshot = product.ProductType.Unit.Name,
                AllowDecimalSnapshot = product.ProductType.Unit.AllowDecimal,
                Quantity = qty,
                UnitPrice = unitPrice,
                LineTotal = lineTotal
            });
        }

        receipt.TotalAmount = ValidationHelpers.RoundMoney(total);
    }

    private static ServiceResult CheckPaymentAmount(PaymentMethod method, decimal totalAmount, decimal receivedAmount)
    {
        var received = ValidationHelpers.RoundMoney(receivedAmount);
        if (received < totalAmount)
        {
            return ServiceResult.Validation($"Số tiền khách đưa ({received:N0} ₫) chưa đủ tổng tiền phiếu ({totalAmount:N0} ₫).");
        }

        if (method == PaymentMethod.BankTransfer && received != totalAmount)
        {
            return ServiceResult.Validation($"Thanh toán chuyển khoản phải ghi nhận đúng tổng tiền phiếu ({totalAmount:N0} ₫).");
        }

        return ServiceResult.Ok();
    }

    private static ServiceResult ValidateAndApplyPayment(SaleReceipt receipt, PaymentMethod method, decimal receivedAmount)
    {
        var check = CheckPaymentAmount(method, receipt.TotalAmount, receivedAmount);
        if (!check.Succeeded)
        {
            return check;
        }

        receipt.ReceivedAmount = ValidationHelpers.RoundMoney(receivedAmount);
        receipt.ChangeAmount = ValidationHelpers.RoundMoney(receipt.ReceivedAmount - receipt.TotalAmount);
        return ServiceResult.Ok();
    }

    internal static SaleReceiptDto MapToDto(SaleReceipt r) => new(
        r.Id,
        r.VoucherCode,
        r.ReceiptDate,
        r.CustomerId,
        r.Customer?.Code,
        r.CustomerNameSnapshot,
        r.CustomerPhoneSnapshot,
        r.PaymentMethod,
        r.PaymentMethod.ToVietnameseLabel(),
        r.TotalAmount,
        r.ReceivedAmount,
        r.ChangeAmount,
        r.Note,
        r.Status,
        r.Status.ToVietnameseLabel(),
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
        r.Lines.Select(l => new SaleReceiptLineDto(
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
