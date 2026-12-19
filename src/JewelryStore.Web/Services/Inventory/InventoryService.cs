using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Inventory;

public interface IInventoryService
{
    Task<IReadOnlyList<ProductStockDto>> SearchStockAsync(StockFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockAsOfDateItemDto>> GetStockAsOfDateAsync(DateOnly asOfDate, int? productId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockLedgerEntryDto>> GetLedgerAsync(StockLedgerFilterRequest? filter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Áp dụng biến động tồn kho nguyên tử trong transaction hiện tại,
    /// chặn tuyệt đối tồn kho âm và ghi sổ phát sinh StockLedgerEntry.
    /// </summary>
    Task<ServiceResult> ApplyStockDeltasAsync(
        IReadOnlyDictionary<int, (decimal Delta, decimal UnitPrice)> deltas,
        DateOnly transactionDate,
        VoucherKind voucherKind,
        int voucherId,
        string voucherCode,
        StockMovementType movementType,
        string actorId,
        string? note,
        CancellationToken cancellationToken = default);
}

public sealed class InventoryService : IInventoryService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly IClock _clock;

    public InventoryService(ISalesInventoryDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProductStockDto>> SearchStockAsync(StockFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var threshold = filter?.LowStockThreshold ?? 3m;
        var query = _db.Products
            .AsNoTracking()
            .Include(p => p.ProductType)
                .ThenInclude(pt => pt.Unit)
            .AsQueryable();

        if (filter is not null)
        {
            if (filter.ProductTypeId.HasValue)
            {
                query = query.Where(p => p.ProductTypeId == filter.ProductTypeId.Value);
            }

            if (filter.IsActive.HasValue)
            {
                query = query.Where(p => p.IsActive == filter.IsActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.Trim().ToLower();
                query = query.Where(p => p.Code.ToLower().Contains(kw) || p.Name.ToLower().Contains(kw));
            }
        }

        var products = await query.OrderBy(p => p.Code).ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(filter?.StockLevel))
        {
            products = filter.StockLevel.Trim().ToLowerInvariant() switch
            {
                "low" => products.Where(p => p.CurrentStock <= threshold).ToList(),
                "zero" => products.Where(p => p.CurrentStock == 0m).ToList(),
                "avail" => products.Where(p => p.CurrentStock > 0m).ToList(),
                _ => products
            };
        }

        return products.Select(p => new ProductStockDto(
            p.Id,
            p.Code,
            p.Name,
            p.ProductTypeId,
            p.ProductType.Name,
            p.ProductType.Unit.Name,
            p.ProductType.Unit.AllowDecimal,
            p.PurchasePrice,
            ValidationHelpers.CalculateSellingPrice(p.PurchasePrice, p.ProductType.ProfitMarginPercent),
            p.OpeningStock,
            p.CurrentStock,
            ValidationHelpers.RoundMoney(p.CurrentStock * p.PurchasePrice),
            p.CurrentStock <= threshold,
            p.IsActive)).ToList();
    }

    public async Task<IReadOnlyList<StockAsOfDateItemDto>> GetStockAsOfDateAsync(
        DateOnly asOfDate,
        int? productId = null,
        CancellationToken cancellationToken = default)
    {
        var productQuery = _db.Products
            .AsNoTracking()
            .Include(p => p.ProductType)
                .ThenInclude(pt => pt.Unit)
            .AsQueryable();

        if (productId.HasValue)
        {
            productQuery = productQuery.Where(p => p.Id == productId.Value);
        }

        var products = await productQuery.OrderBy(p => p.Code).ToListAsync(cancellationToken);
        var productIds = products.Select(p => p.Id).ToList();

        var purchasedRows = await _db.PurchaseReceiptLines
            .AsNoTracking()
            .Where(l => productIds.Contains(l.ProductId)
                && l.PurchaseReceipt.ReceiptDate <= asOfDate
                && (l.PurchaseReceipt.Status == VoucherStatus.PendingApproval
                    || l.PurchaseReceipt.Status == VoucherStatus.Approved))
            .Select(l => new { l.ProductId, l.Quantity })
            .ToListAsync(cancellationToken);

        var purchasedByProduct = purchasedRows
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var soldRows = await _db.SaleReceiptLines
            .AsNoTracking()
            .Where(l => productIds.Contains(l.ProductId)
                && l.SaleReceipt.ReceiptDate <= asOfDate
                && (l.SaleReceipt.Status == VoucherStatus.PendingApproval
                    || l.SaleReceipt.Status == VoucherStatus.Approved))
            .Select(l => new { l.ProductId, l.Quantity })
            .ToListAsync(cancellationToken);

        var soldByProduct = soldRows
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        return products.Select(p =>
        {
            var purchased = purchasedByProduct.GetValueOrDefault(p.Id, 0m);
            var sold = soldByProduct.GetValueOrDefault(p.Id, 0m);
            var stock = ValidationHelpers.RoundQuantity(p.OpeningStock + purchased - sold);
            return new StockAsOfDateItemDto(
                p.Id,
                p.Code,
                p.Name,
                p.ProductType.Unit.Name,
                p.ProductType.Unit.AllowDecimal,
                asOfDate,
                p.OpeningStock,
                ValidationHelpers.RoundQuantity(purchased),
                ValidationHelpers.RoundQuantity(sold),
                stock);
        }).ToList();
    }

    public async Task<IReadOnlyList<StockLedgerEntryDto>> GetLedgerAsync(
        StockLedgerFilterRequest? filter = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.StockLedgerEntries
            .AsNoTracking()
            .Include(e => e.Product)
            .AsQueryable();

        if (filter is not null)
        {
            if (filter.ProductId.HasValue)
            {
                query = query.Where(e => e.ProductId == filter.ProductId.Value);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(e => e.TransactionDate >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(e => e.TransactionDate <= filter.ToDate.Value);
            }
        }

        return await query
            .OrderByDescending(e => e.TransactionDate)
            .ThenByDescending(e => e.Id)
            .Select(e => new StockLedgerEntryDto(
                e.Id,
                e.ProductId,
                e.Product.Code,
                e.Product.Name,
                e.TransactionDate,
                e.VoucherKind,
                e.VoucherId,
                e.VoucherCode,
                e.MovementType,
                e.QuantityChange,
                e.UnitPrice,
                e.BalanceAfter,
                e.ActorId,
                e.Note,
                e.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult> ApplyStockDeltasAsync(
        IReadOnlyDictionary<int, (decimal Delta, decimal UnitPrice)> deltas,
        DateOnly transactionDate,
        VoucherKind voucherKind,
        int voucherId,
        string voucherCode,
        StockMovementType movementType,
        string actorId,
        string? note,
        CancellationToken cancellationToken = default)
    {
        var nonZeroDeltas = deltas
            .Where(kv => kv.Value.Delta != 0m)
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        if (nonZeroDeltas.Count == 0)
        {
            return ServiceResult.Ok();
        }

        var productIds = nonZeroDeltas.Keys.ToList();
        var products = await _db.Products
            .Include(p => p.ProductType)
                .ThenInclude(pt => pt.Unit)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var (productId, (delta, _)) in nonZeroDeltas)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                return ServiceResult.NotFound($"Không tìm thấy sản phẩm có Id={productId}.");
            }

            var newStock = ValidationHelpers.RoundQuantity(product.CurrentStock + delta);
            if (newStock < 0m)
            {
                return ServiceResult.Validation(
                    $"Không thể thực hiện: sản phẩm '{product.Code} - {product.Name}' sẽ bị tồn kho âm ({newStock:0.###} {product.ProductType.Unit.Name}, tồn hiện tại: {product.CurrentStock:0.###}).");
            }
        }

        var now = _clock.UtcNow;
        foreach (var (productId, (delta, unitPrice)) in nonZeroDeltas)
        {
            var product = products[productId];
            var roundedDelta = ValidationHelpers.RoundQuantity(delta);
            var newStock = ValidationHelpers.RoundQuantity(product.CurrentStock + roundedDelta);

            product.CurrentStock = newStock;
            product.ConcurrencyVersion++;
            product.UpdatedAt = now;

            _db.StockLedgerEntries.Add(new StockLedgerEntry
            {
                ProductId = productId,
                TransactionDate = transactionDate,
                VoucherKind = voucherKind,
                VoucherId = voucherId,
                VoucherCode = voucherCode,
                MovementType = movementType,
                QuantityChange = roundedDelta,
                UnitPrice = ValidationHelpers.RoundMoney(unitPrice),
                BalanceAfter = newStock,
                ActorId = actorId,
                Note = note,
                CreatedAt = now
            });
        }

        return ServiceResult.Ok();
    }
}
