using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Catalog;

public interface IProductTypeService
{
    Task<IReadOnlyList<ProductTypeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductTypeDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductTypeDto>> CreateAsync(CreateProductTypeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductTypeDto>> UpdateAsync(int id, UpdateProductTypeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class ProductTypeService : IProductTypeService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public ProductTypeService(ISalesInventoryDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProductTypeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.ProductTypes
            .AsNoTracking()
            .Include(pt => pt.Unit)
            .OrderBy(pt => pt.Code)
            .Select(pt => new ProductTypeDto(
                pt.Id,
                pt.Code,
                pt.Name,
                pt.UnitId,
                pt.Unit.Name,
                pt.Unit.AllowDecimal,
                pt.ProfitMarginPercent,
                pt.IsActive,
                pt.Products.Any()))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<ProductTypeDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var dto = await _db.ProductTypes
            .AsNoTracking()
            .Include(pt => pt.Unit)
            .Where(pt => pt.Id == id)
            .Select(pt => new ProductTypeDto(
                pt.Id,
                pt.Code,
                pt.Name,
                pt.UnitId,
                pt.Unit.Name,
                pt.Unit.AllowDecimal,
                pt.ProfitMarginPercent,
                pt.IsActive,
                pt.Products.Any()))
            .FirstOrDefaultAsync(cancellationToken);

        return dto is null
            ? ServiceResult<ProductTypeDto>.NotFound("Không tìm thấy loại sản phẩm.")
            : ServiceResult<ProductTypeDto>.Ok(dto);
    }

    public async Task<ServiceResult<ProductTypeDto>> CreateAsync(CreateProductTypeRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<ProductTypeDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được thêm loại sản phẩm.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<ProductTypeDto>.Validation("Tên loại sản phẩm là bắt buộc.");
        }

        if (request.ProfitMarginPercent < 0m || request.ProfitMarginPercent > 500m)
        {
            return ServiceResult<ProductTypeDto>.Validation("Tỷ lệ lợi nhuận phải nằm trong khoảng 0% đến 500%.");
        }

        var unit = await _db.Units.FirstOrDefaultAsync(u => u.Id == request.UnitId, cancellationToken);
        if (unit is null || !unit.IsActive)
        {
            return ServiceResult<ProductTypeDto>.Validation("Đơn vị tính không tồn tại hoặc đã ngừng sử dụng.");
        }

        var nameLower = name.ToLower();
        if (await _db.ProductTypes.AnyAsync(pt => pt.Name.ToLower() == nameLower, cancellationToken))
        {
            return ServiceResult<ProductTypeDto>.Conflict($"Loại sản phẩm '{name}' đã tồn tại.");
        }

        var existingCodes = await _db.ProductTypes.Select(pt => pt.Code).ToListAsync(cancellationToken);
        var entity = new ProductType
        {
            Code = ValidationHelpers.GenerateNextCode("LSP", existingCodes, 2),
            Name = name,
            UnitId = unit.Id,
            ProfitMarginPercent = Math.Round(request.ProfitMarginPercent, 2, MidpointRounding.AwayFromZero),
            IsActive = true,
            CreatedAt = _clock.UtcNow
        };

        _db.ProductTypes.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProductTypeDto>.Ok(
            new ProductTypeDto(entity.Id, entity.Code, entity.Name, unit.Id, unit.Name, unit.AllowDecimal, entity.ProfitMarginPercent, entity.IsActive, false),
            "Thêm loại sản phẩm thành công.");
    }

    public async Task<ServiceResult<ProductTypeDto>> UpdateAsync(int id, UpdateProductTypeRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<ProductTypeDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được sửa loại sản phẩm.");
        }

        var entity = await _db.ProductTypes.Include(pt => pt.Unit).FirstOrDefaultAsync(pt => pt.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<ProductTypeDto>.NotFound("Không tìm thấy loại sản phẩm.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<ProductTypeDto>.Validation("Tên loại sản phẩm là bắt buộc.");
        }

        if (request.ProfitMarginPercent < 0m || request.ProfitMarginPercent > 500m)
        {
            return ServiceResult<ProductTypeDto>.Validation("Tỷ lệ lợi nhuận phải nằm trong khoảng 0% đến 500%.");
        }

        var nameLower = name.ToLower();
        if (await _db.ProductTypes.AnyAsync(pt => pt.Id != id && pt.Name.ToLower() == nameLower, cancellationToken))
        {
            return ServiceResult<ProductTypeDto>.Conflict($"Loại sản phẩm '{name}' đã tồn tại.");
        }

        var hasProducts = await _db.Products.AnyAsync(p => p.ProductTypeId == id, cancellationToken);
        if (hasProducts && request.UnitId != entity.UnitId)
        {
            return ServiceResult<ProductTypeDto>.Conflict("Loại sản phẩm đã có sản phẩm liên kết nên không được thay đổi Đơn vị tính.");
        }

        Unit targetUnit = entity.Unit;
        if (request.UnitId != entity.UnitId)
        {
            var foundUnit = await _db.Units.FirstOrDefaultAsync(u => u.Id == request.UnitId && u.IsActive, cancellationToken);
            if (foundUnit is null)
            {
                return ServiceResult<ProductTypeDto>.Validation("Đơn vị tính không tồn tại hoặc đã ngừng sử dụng.");
            }
            targetUnit = foundUnit;
        }

        entity.Name = name;
        entity.UnitId = targetUnit.Id;
        entity.ProfitMarginPercent = Math.Round(request.ProfitMarginPercent, 2, MidpointRounding.AwayFromZero);
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<ProductTypeDto>.Ok(
            new ProductTypeDto(entity.Id, entity.Code, entity.Name, targetUnit.Id, targetUnit.Name, targetUnit.AllowDecimal, entity.ProfitMarginPercent, entity.IsActive, hasProducts),
            "Cập nhật loại sản phẩm thành công.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được xóa loại sản phẩm.");
        }

        var entity = await _db.ProductTypes.FirstOrDefaultAsync(pt => pt.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.NotFound("Không tìm thấy loại sản phẩm.");
        }

        var hasProducts = await _db.Products.AnyAsync(p => p.ProductTypeId == id, cancellationToken);
        if (hasProducts)
        {
            return ServiceResult.Conflict($"Loại sản phẩm '{entity.Name}' đã có sản phẩm liên kết, không thể xóa vật lý.");
        }

        _db.ProductTypes.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Đã xóa loại sản phẩm.");
    }
}
