using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Purchases;
using JewelryStore.Web.Services.Sales;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Approvals;

public interface IVoucherApprovalService
{
    Task<ServiceResult<IReadOnlyList<ApprovalQueueItemDto>>> GetQueueAsync(
        ApprovalQueueFilterRequest? filter = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> SubmitAsync(VoucherKind kind, int voucherId, CancellationToken cancellationToken = default);
    Task<ServiceResult> ApproveAsync(VoucherKind kind, int voucherId, CancellationToken cancellationToken = default);
    Task<ServiceResult> RejectAsync(VoucherKind kind, int voucherId, RejectVoucherRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VoucherApprovalLogDto>> GetLogsAsync(
        VoucherKind? kind = null,
        int? voucherId = null,
        CancellationToken cancellationToken = default);
}

public sealed class VoucherApprovalService : IVoucherApprovalService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly IPurchaseService _purchaseService;
    private readonly ISaleService _saleService;
    private readonly ICurrentUserAccessor _currentUser;

    public VoucherApprovalService(
        ISalesInventoryDbContext db,
        IPurchaseService purchaseService,
        ISaleService saleService,
        ICurrentUserAccessor currentUser)
    {
        _db = db;
        _purchaseService = purchaseService;
        _saleService = saleService;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<IReadOnlyList<ApprovalQueueItemDto>>> GetQueueAsync(
        ApprovalQueueFilterRequest? filter = null,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanApproveVouchers)
        {
            return ServiceResult<IReadOnlyList<ApprovalQueueItemDto>>.Forbidden(
                "Chức năng hàng đợi duyệt chứng từ chỉ dành cho Quản lý hoặc tài khoản được cấp quyền duyệt.");
        }

        var items = new List<ApprovalQueueItemDto>();

        if (filter?.VoucherKind is null or VoucherKind.Purchase)
        {
            var purchaseQuery = _db.PurchaseReceipts
                .AsNoTracking()
                .Include(r => r.Supplier)
                .Include(r => r.Lines)
                .AsQueryable();

            if (filter?.Status is not null)
            {
                purchaseQuery = purchaseQuery.Where(r => r.Status == filter.Status.Value);
            }

            var purchases = await purchaseQuery.ToListAsync(cancellationToken);
            items.AddRange(purchases.Select(r => new ApprovalQueueItemDto(
                VoucherKind.Purchase,
                "Phiếu mua hàng",
                r.Id,
                r.VoucherCode,
                r.ReceiptDate,
                r.CreatedBy,
                r.CreatedByName,
                r.Supplier.Name,
                r.Lines.Count,
                r.TotalAmount,
                r.Status,
                r.Status.ToVietnameseLabel(),
                r.ApprovedByName,
                r.ApprovedAt,
                r.RejectReason,
                r.CancelReason)));
        }

        if (filter?.VoucherKind is null or VoucherKind.Sale)
        {
            var saleQuery = _db.SaleReceipts
                .AsNoTracking()
                .Include(r => r.Lines)
                .AsQueryable();

            if (filter?.Status is not null)
            {
                saleQuery = saleQuery.Where(r => r.Status == filter.Status.Value);
            }

            var sales = await saleQuery.ToListAsync(cancellationToken);
            items.AddRange(sales.Select(r => new ApprovalQueueItemDto(
                VoucherKind.Sale,
                "Phiếu bán hàng",
                r.Id,
                r.VoucherCode,
                r.ReceiptDate,
                r.CreatedBy,
                r.CreatedByName,
                r.CustomerNameSnapshot,
                r.Lines.Count,
                r.TotalAmount,
                r.Status,
                r.Status.ToVietnameseLabel(),
                r.ApprovedByName,
                r.ApprovedAt,
                r.RejectReason,
                r.CancelReason)));
        }

        var ordered = items
            .OrderBy(x => x.Status == VoucherStatus.PendingApproval ? 0 : 1)
            .ThenByDescending(x => x.ReceiptDate)
            .ThenByDescending(x => x.VoucherCode)
            .ToList();

        return ServiceResult<IReadOnlyList<ApprovalQueueItemDto>>.Ok(ordered);
    }

    public async Task<ServiceResult> SubmitAsync(VoucherKind kind, int voucherId, CancellationToken cancellationToken = default)
    {
        return kind switch
        {
            VoucherKind.Purchase => await _purchaseService.SubmitForApprovalAsync(voucherId, cancellationToken),
            VoucherKind.Sale => await _saleService.SubmitForApprovalAsync(voucherId, cancellationToken),
            _ => ServiceResult.Validation("Loại chứng từ không hợp lệ.")
        };
    }

    public async Task<ServiceResult> ApproveAsync(VoucherKind kind, int voucherId, CancellationToken cancellationToken = default)
    {
        return kind switch
        {
            VoucherKind.Purchase => await _purchaseService.ApproveAsync(voucherId, cancellationToken),
            VoucherKind.Sale => await _saleService.ApproveAsync(voucherId, cancellationToken),
            _ => ServiceResult.Validation("Loại chứng từ không hợp lệ.")
        };
    }

    public async Task<ServiceResult> RejectAsync(
        VoucherKind kind,
        int voucherId,
        RejectVoucherRequest request,
        CancellationToken cancellationToken = default)
    {
        return kind switch
        {
            VoucherKind.Purchase => await _purchaseService.RejectAsync(voucherId, request, cancellationToken),
            VoucherKind.Sale => await _saleService.RejectAsync(voucherId, request, cancellationToken),
            _ => ServiceResult.Validation("Loại chứng từ không hợp lệ.")
        };
    }

    public async Task<IReadOnlyList<VoucherApprovalLogDto>> GetLogsAsync(
        VoucherKind? kind = null,
        int? voucherId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.VoucherApprovalLogs.AsNoTracking().AsQueryable();

        if (kind.HasValue)
        {
            query = query.Where(l => l.VoucherKind == kind.Value);
        }

        if (voucherId.HasValue)
        {
            query = query.Where(l => l.VoucherId == voucherId.Value);
        }

        var logs = await query
            .OrderByDescending(l => l.CreatedAt)
            .ThenByDescending(l => l.Id)
            .ToListAsync(cancellationToken);

        return logs
            .Select(l => new VoucherApprovalLogDto(
                l.Id,
                l.VoucherKind,
                l.VoucherId,
                l.VoucherCode,
                l.Action,
                l.FromStatus.HasValue ? l.FromStatus.Value.ToVietnameseLabel() : null,
                l.ToStatus.ToVietnameseLabel(),
                l.ActorId,
                l.ActorName,
                l.Reason,
                l.CreatedAt))
            .ToList();
    }
}
