using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Reports;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Reports;

public interface ISalesInventoryReportService
{
    Task<ServiceResult<MonthlyInventoryReportDto>> GetMonthlyInventoryReportAsync(
        string? yearMonth = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MonthlySalesRevenueReportDto>> GetMonthlySalesRevenueReportAsync(
        string? yearMonth = null,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<MonthlyPurchaseReportDto>> GetMonthlyPurchaseReportAsync(
        string? yearMonth = null,
        CancellationToken cancellationToken = default);
}

public sealed class SalesInventoryReportService : ISalesInventoryReportService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly IPeriodLockChecker _periodLock;
    private readonly ICurrentUserAccessor _currentUser;

    public SalesInventoryReportService(
        ISalesInventoryDbContext db,
        IPeriodLockChecker periodLock,
        ICurrentUserAccessor currentUser)
    {
        _db = db;
        _periodLock = periodLock;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<MonthlyInventoryReportDto>> GetMonthlyInventoryReportAsync(
        string? yearMonth = null,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanViewReports)
        {
            return ServiceResult<MonthlyInventoryReportDto>.Forbidden("Tài khoản của bạn chưa được cấp quyền xem Báo cáo tồn kho.");
        }

        if (!ValidationHelpers.TryParseYearMonth(yearMonth, out var periodStart, out var periodEnd, out var normalizedYm))
        {
            return ServiceResult<MonthlyInventoryReportDto>.Validation("Tháng báo cáo không hợp lệ (định dạng chuẩn yyyy-MM, ví dụ: 2026-12).");
        }

        var products = await _db.Products
            .AsNoTracking()
            .Include(p => p.ProductType)
                .ThenInclude(pt => pt.Unit)
            .OrderBy(p => p.Code)
            .ToListAsync(cancellationToken);

        var purchaseLinesUpToPeriodEnd = await _db.PurchaseReceiptLines
            .AsNoTracking()
            .Where(l => l.PurchaseReceipt.ReceiptDate <= periodEnd
                && (l.PurchaseReceipt.Status == VoucherStatus.PendingApproval
                    || l.PurchaseReceipt.Status == VoucherStatus.Approved))
            .Select(l => new { l.ProductId, l.PurchaseReceipt.ReceiptDate, l.Quantity })
            .ToListAsync(cancellationToken);

        var saleLinesUpToPeriodEnd = await _db.SaleReceiptLines
            .AsNoTracking()
            .Where(l => l.SaleReceipt.ReceiptDate <= periodEnd
                && (l.SaleReceipt.Status == VoucherStatus.PendingApproval
                    || l.SaleReceipt.Status == VoucherStatus.Approved))
            .Select(l => new { l.ProductId, l.SaleReceipt.ReceiptDate, l.Quantity })
            .ToListAsync(cancellationToken);

        var purchaseBefore = purchaseLinesUpToPeriodEnd
            .Where(x => x.ReceiptDate < periodStart)
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var saleBefore = saleLinesUpToPeriodEnd
            .Where(x => x.ReceiptDate < periodStart)
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var purchaseDuring = purchaseLinesUpToPeriodEnd
            .Where(x => x.ReceiptDate >= periodStart)
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var saleDuring = saleLinesUpToPeriodEnd
            .Where(x => x.ReceiptDate >= periodStart)
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var rows = new List<MonthlyInventoryRowDto>();
        decimal totalClosingValue = 0m;

        foreach (var p in products)
        {
            var openQty = ValidationHelpers.RoundQuantity(
                p.OpeningStock
                + purchaseBefore.GetValueOrDefault(p.Id, 0m)
                - saleBefore.GetValueOrDefault(p.Id, 0m));
            var buyQty = ValidationHelpers.RoundQuantity(purchaseDuring.GetValueOrDefault(p.Id, 0m));
            var sellQty = ValidationHelpers.RoundQuantity(saleDuring.GetValueOrDefault(p.Id, 0m));
            var closeQty = ValidationHelpers.RoundQuantity(openQty + buyQty - sellQty);
            var closeVal = ValidationHelpers.RoundMoney(closeQty * p.PurchasePrice);
            totalClosingValue += closeVal;

            rows.Add(new MonthlyInventoryRowDto(
                p.Id,
                p.Code,
                p.Name,
                p.ProductType.Name,
                p.ProductType.Unit.Name,
                openQty,
                buyQty,
                sellQty,
                closeQty,
                closeVal));
        }

        var periodStatus = await _periodLock.GetPeriodStatusAsync(normalizedYm, cancellationToken);

        return ServiceResult<MonthlyInventoryReportDto>.Ok(new MonthlyInventoryReportDto(
            normalizedYm,
            periodStart,
            periodEnd,
            periodStatus,
            periodStatus.ToVietnameseLabel(),
            ValidationHelpers.RoundMoney(totalClosingValue),
            rows));
    }

    public async Task<ServiceResult<MonthlySalesRevenueReportDto>> GetMonthlySalesRevenueReportAsync(
        string? yearMonth = null,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanViewReports)
        {
            return ServiceResult<MonthlySalesRevenueReportDto>.Forbidden("Tài khoản của bạn chưa được cấp quyền xem Báo cáo doanh thu.");
        }

        if (!ValidationHelpers.TryParseYearMonth(yearMonth, out var periodStart, out var periodEnd, out var normalizedYm))
        {
            return ServiceResult<MonthlySalesRevenueReportDto>.Validation("Tháng báo cáo không hợp lệ (định dạng chuẩn yyyy-MM, ví dụ: 2026-12).");
        }

        var monthSales = await _db.SaleReceipts
            .AsNoTracking()
            .Where(r => r.ReceiptDate >= periodStart && r.ReceiptDate <= periodEnd)
            .Select(r => new { r.ReceiptDate, r.Status, r.TotalAmount })
            .ToListAsync(cancellationToken);

        // CHỈ tính phiếu bán Đã duyệt vào doanh thu chính thức
        var approvedSales = monthSales.Where(s => s.Status == VoucherStatus.Approved).ToList();
        var totalApprovedRevenue = ValidationHelpers.RoundMoney(approvedSales.Sum(s => s.TotalAmount));

        var dailyRows = approvedSales
            .GroupBy(s => s.ReceiptDate)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var dayRevenue = ValidationHelpers.RoundMoney(g.Sum(x => x.TotalAmount));
                var share = totalApprovedRevenue > 0m
                    ? Math.Round((dayRevenue / totalApprovedRevenue) * 100m, 2, MidpointRounding.AwayFromZero)
                    : 0m;
                return new DailySalesRevenueRowDto(g.Key, g.Count(), dayRevenue, share);
            })
            .ToList();

        var orderedStatuses = new[]
        {
            VoucherStatus.Approved,
            VoucherStatus.PendingApproval,
            VoucherStatus.Draft,
            VoucherStatus.Rejected,
            VoucherStatus.Cancelled
        };

        var breakdown = orderedStatuses.Select(st =>
        {
            var group = monthSales.Where(s => s.Status == st).ToList();
            return new SalesStatusBreakdownDto(
                st,
                st.ToVietnameseLabel(),
                group.Count,
                ValidationHelpers.RoundMoney(group.Sum(x => x.TotalAmount)),
                st == VoucherStatus.Approved);
        }).ToList();

        var periodStatus = await _periodLock.GetPeriodStatusAsync(normalizedYm, cancellationToken);

        return ServiceResult<MonthlySalesRevenueReportDto>.Ok(new MonthlySalesRevenueReportDto(
            normalizedYm,
            periodStatus,
            periodStatus.ToVietnameseLabel(),
            approvedSales.Count,
            totalApprovedRevenue,
            dailyRows,
            breakdown));
    }

    public async Task<ServiceResult<MonthlyPurchaseReportDto>> GetMonthlyPurchaseReportAsync(
        string? yearMonth = null,
        CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanViewReports)
        {
            return ServiceResult<MonthlyPurchaseReportDto>.Forbidden("Tài khoản của bạn chưa được cấp quyền xem Báo cáo mua hàng.");
        }

        if (!ValidationHelpers.TryParseYearMonth(yearMonth, out var periodStart, out var periodEnd, out var normalizedYm))
        {
            return ServiceResult<MonthlyPurchaseReportDto>.Validation("Tháng báo cáo không hợp lệ (định dạng chuẩn yyyy-MM, ví dụ: 2026-12).");
        }

        var purchases = await _db.PurchaseReceipts
            .AsNoTracking()
            .Include(r => r.Supplier)
            .Where(r => r.ReceiptDate >= periodStart
                && r.ReceiptDate <= periodEnd
                && (r.Status == VoucherStatus.Approved || r.Status == VoucherStatus.PendingApproval))
            .ToListAsync(cancellationToken);

        var bySupplier = purchases
            .GroupBy(r => new { r.SupplierId, r.Supplier.Code, r.Supplier.Name })
            .OrderBy(g => g.Key.Code)
            .Select(g =>
            {
                var approved = g.Where(x => x.Status == VoucherStatus.Approved).ToList();
                var pending = g.Where(x => x.Status == VoucherStatus.PendingApproval).ToList();
                return new MonthlyPurchaseSupplierSummaryDto(
                    g.Key.SupplierId,
                    g.Key.Code,
                    g.Key.Name,
                    approved.Count,
                    ValidationHelpers.RoundMoney(approved.Sum(x => x.TotalAmount)),
                    pending.Count,
                    ValidationHelpers.RoundMoney(pending.Sum(x => x.TotalAmount)));
            })
            .ToList();

        var periodStatus = await _periodLock.GetPeriodStatusAsync(normalizedYm, cancellationToken);

        return ServiceResult<MonthlyPurchaseReportDto>.Ok(new MonthlyPurchaseReportDto(
            normalizedYm,
            periodStatus,
            periodStatus.ToVietnameseLabel(),
            purchases.Count(r => r.Status == VoucherStatus.Approved),
            ValidationHelpers.RoundMoney(purchases.Where(r => r.Status == VoucherStatus.Approved).Sum(r => r.TotalAmount)),
            purchases.Count(r => r.Status == VoucherStatus.PendingApproval),
            ValidationHelpers.RoundMoney(purchases.Where(r => r.Status == VoucherStatus.PendingApproval).Sum(r => r.TotalAmount)),
            bySupplier));
    }
}
