using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Catalog;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> SearchAsync(ProductFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class ProductService : IProductService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public ProductService(ISalesInventoryDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProductDto>> SearchAsync(ProductFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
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
        var productIds = products.Select(p => p.Id).ToList();

        var usedInPurchases = await _db.PurchaseReceiptLines
            .Where(l => productIds.Contains(l.ProductId))
            .Select(l => l.ProductId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var usedInSales = await _db.SaleReceiptLines
            .Where(l => productIds.Contains(l.ProductId))
            .Select(l => l.ProductId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var usedInLedger = await _db.StockLedgerEntries
            .Where(l => productIds.Contains(l.ProductId))
            .Select(l => l.ProductId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var usedSet = usedInPurchases.Concat(usedInSales).Concat(usedInLedger).ToHashSet();

        return products.Select(p => MapToDto(p, usedSet.Contains(p.Id))).ToList();
    }

    public async Task<ServiceResult<ProductDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.Products
            .AsNoTracking()
            .Include(p => p.ProductType)
                .ThenInclude(pt => pt.Unit)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (entity is null)
        {
            return ServiceResult<ProductDto>.NotFound("Không tìm thấy sản phẩm.");
        }

        var hasTx = await HasTransactionsAsync(id, cancellationToken);
        return ServiceResult<ProductDto>.Ok(MapToDto(entity, hasTx));
    }

    public async Task<ServiceResult<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<ProductDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được thêm sản phẩm.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<ProductDto>.Validation("Tên sản phẩm là bắt buộc.");
        }

        if (request.PurchasePrice <= 0m)
        {
            return ServiceResult<ProductDto>.Validation("Đơn giá mua phải lớn hơn 0.");
        }

        if (request.OpeningStock < 0m)
        {
            return ServiceResult<ProductDto>.Validation("Số lượng tồn đầu kỳ không được âm.");
        }

        var productType = await _db.ProductTypes
            .Include(pt => pt.Unit)
            .FirstOrDefaultAsync(pt => pt.Id == request.ProductTypeId && pt.IsActive, cancellationToken);
        if (productType is null)
        {
            return ServiceResult<ProductDto>.Validation("Loại sản phẩm không tồn tại hoặc đã ngừng sử dụng.");
        }

        if (request.OpeningStock > 0m && !ValidationHelpers.IsQuantityValidForUnit(request.OpeningStock, productType.Unit.AllowDecimal))
        {
            return ServiceResult<ProductDto>.Validation($"Đơn vị tính '{productType.Unit.Name}' chỉ cho phép số lượng tồn đầu hợp lệ (không nhập số lẻ với đơn vị nguyên).");
        }

        var nameLower = name.ToLower();
        if (await _db.Products.AnyAsync(p => p.Name.ToLower() == nameLower, cancellationToken))
        {
            return ServiceResult<ProductDto>.Conflict($"Sản phẩm '{name}' đã tồn tại trong danh mục.");
        }

        var existingCodes = await _db.Products.Select(p => p.Code).ToListAsync(cancellationToken);
        var opening = ValidationHelpers.RoundQuantity(request.OpeningStock);

        var entity = new Product
        {
            Code = ValidationHelpers.GenerateNextCode("SP", existingCodes, 3),
            Name = name,
            ProductTypeId = productType.Id,
            ProductType = productType,
            PurchasePrice = ValidationHelpers.RoundMoney(request.PurchasePrice),
            OpeningStock = opening,
            CurrentStock = opening,
            Material = request.Material?.Trim(),
            GoldPurity = request.GoldPurity?.Trim(),
            WeightDescription = request.WeightDescription?.Trim(),
            WarrantyPolicy = request.WarrantyPolicy?.Trim(),
            Description = request.Description?.Trim(),
            ImageKey = string.IsNullOrWhiteSpace(request.ImageKey) ? "ring-solitaire.jpg" : request.ImageKey.Trim(),
            IsActive = request.IsActive,
            CreatedAt = _clock.UtcNow
        };

        _db.Products.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProductDto>.Ok(MapToDto(entity, false), "Thêm sản phẩm thành công.");
    }

    public async Task<ServiceResult<ProductDto>> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<ProductDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được cập nhật sản phẩm.");
        }

        var entity = await _db.Products
            .Include(p => p.ProductType)
                .ThenInclude(pt => pt.Unit)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (entity is null)
        {
            return ServiceResult<ProductDto>.NotFound("Không tìm thấy sản phẩm.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<ProductDto>.Validation("Tên sản phẩm là bắt buộc.");
        }

        if (request.PurchasePrice <= 0m)
        {
            return ServiceResult<ProductDto>.Validation("Đơn giá mua phải lớn hơn 0.");
        }

        var nameLower = name.ToLower();
        if (await _db.Products.AnyAsync(p => p.Id != id && p.Name.ToLower() == nameLower, cancellationToken))
        {
            return ServiceResult<ProductDto>.Conflict($"Sản phẩm '{name}' đã tồn tại trong danh mục.");
        }

        var targetType = await _db.ProductTypes
            .Include(pt => pt.Unit)
            .FirstOrDefaultAsync(pt => pt.Id == request.ProductTypeId && pt.IsActive, cancellationToken);
        if (targetType is null)
        {
            return ServiceResult<ProductDto>.Validation("Loại sản phẩm không tồn tại hoặc đã ngừng sử dụng.");
        }

        var hasTx = await HasTransactionsAsync(id, cancellationToken);
        if (hasTx && targetType.UnitId != entity.ProductType.UnitId)
        {
            return ServiceResult<ProductDto>.Conflict("Sản phẩm đã phát sinh giao dịch nên không được đổi sang loại sản phẩm khác Đơn vị tính.");
        }

        if (!targetType.Unit.AllowDecimal && decimal.Truncate(entity.CurrentStock) != entity.CurrentStock)
        {
            return ServiceResult<ProductDto>.Conflict("Tồn kho hiện tại là số thập phân nên không thể đổi sang đơn vị tính chỉ nhận số nguyên.");
        }

        entity.Name = name;
        entity.ProductTypeId = targetType.Id;
        entity.ProductType = targetType;
        entity.PurchasePrice = ValidationHelpers.RoundMoney(request.PurchasePrice);
        entity.Material = request.Material?.Trim();
        entity.GoldPurity = request.GoldPurity?.Trim();
        entity.WeightDescription = request.WeightDescription?.Trim();
        entity.WarrantyPolicy = request.WarrantyPolicy?.Trim();
        entity.Description = request.Description?.Trim();
        if (!string.IsNullOrWhiteSpace(request.ImageKey))
        {
            entity.ImageKey = request.ImageKey.Trim();
        }
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProductDto>.Ok(MapToDto(entity, hasTx), "Cập nhật sản phẩm thành công.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được xóa sản phẩm.");
        }

        var entity = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.NotFound("Không tìm thấy sản phẩm.");
        }

        if (await HasTransactionsAsync(id, cancellationToken))
        {
            return ServiceResult.Conflict($"Sản phẩm '{entity.Code} - {entity.Name}' đã phát sinh giao dịch nên không thể xóa vật lý. Hãy chuyển sang trạng thái Ngừng kinh doanh.");
        }

        _db.Products.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Đã xóa sản phẩm khỏi danh mục.");
    }

    private async Task<bool> HasTransactionsAsync(int productId, CancellationToken cancellationToken)
    {
        return await _db.PurchaseReceiptLines.AnyAsync(l => l.ProductId == productId, cancellationToken)
            || await _db.SaleReceiptLines.AnyAsync(l => l.ProductId == productId, cancellationToken)
            || await _db.StockLedgerEntries.AnyAsync(l => l.ProductId == productId, cancellationToken);
    }

    private static ProductDto MapToDto(Product p, bool hasTransactions) => new(
        p.Id,
        p.Code,
        p.Name,
        p.ProductTypeId,
        p.ProductType.Code,
        p.ProductType.Name,
        p.ProductType.Unit.Name,
        p.ProductType.Unit.AllowDecimal,
        p.ProductType.ProfitMarginPercent,
        p.PurchasePrice,
        ValidationHelpers.CalculateSellingPrice(p.PurchasePrice, p.ProductType.ProfitMarginPercent),
        p.OpeningStock,
        p.CurrentStock,
        p.Material,
        p.GoldPurity,
        p.WeightDescription,
        p.WarrantyPolicy,
        p.Description,
        p.ImageKey,
        p.IsActive,
        hasTransactions);
}
