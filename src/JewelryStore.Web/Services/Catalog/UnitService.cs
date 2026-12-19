using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Catalog;

public interface IUnitService
{
    Task<IReadOnlyList<UnitDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<UnitDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<UnitDto>> CreateAsync(CreateUnitRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<UnitDto>> UpdateAsync(int id, UpdateUnitRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class UnitService : IUnitService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public UnitService(ISalesInventoryDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<UnitDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Units
            .AsNoTracking()
            .OrderBy(u => u.Code)
            .Select(u => new UnitDto(
                u.Id,
                u.Code,
                u.Name,
                u.AllowDecimal,
                u.IsActive,
                u.ProductTypes.Any()))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<UnitDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var unit = await _db.Units
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UnitDto(
                u.Id,
                u.Code,
                u.Name,
                u.AllowDecimal,
                u.IsActive,
                u.ProductTypes.Any()))
            .FirstOrDefaultAsync(cancellationToken);

        return unit is null
            ? ServiceResult<UnitDto>.NotFound("Không tìm thấy đơn vị tính.")
            : ServiceResult<UnitDto>.Ok(unit);
    }

    public async Task<ServiceResult<UnitDto>> CreateAsync(CreateUnitRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<UnitDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được thêm đơn vị tính.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<UnitDto>.Validation("Tên đơn vị tính là bắt buộc.");
        }

        var nameLower = name.ToLower();
        var exists = await _db.Units.AnyAsync(u => u.Name.ToLower() == nameLower, cancellationToken);
        if (exists)
        {
            return ServiceResult<UnitDto>.Conflict($"Đơn vị tính '{name}' đã tồn tại.");
        }

        var existingCodes = await _db.Units.Select(u => u.Code).ToListAsync(cancellationToken);
        var entity = new Unit
        {
            Code = ValidationHelpers.GenerateNextCode("DVT", existingCodes, 2),
            Name = name,
            AllowDecimal = request.AllowDecimal,
            IsActive = true,
            CreatedAt = _clock.UtcNow
        };

        _db.Units.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<UnitDto>.Ok(
            new UnitDto(entity.Id, entity.Code, entity.Name, entity.AllowDecimal, entity.IsActive, false),
            "Thêm đơn vị tính thành công.");
    }

    public async Task<ServiceResult<UnitDto>> UpdateAsync(int id, UpdateUnitRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<UnitDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được sửa đơn vị tính.");
        }

        var entity = await _db.Units.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<UnitDto>.NotFound("Không tìm thấy đơn vị tính.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<UnitDto>.Validation("Tên đơn vị tính là bắt buộc.");
        }

        var nameLower = name.ToLower();
        var duplicate = await _db.Units.AnyAsync(u => u.Id != id && u.Name.ToLower() == nameLower, cancellationToken);
        if (duplicate)
        {
            return ServiceResult<UnitDto>.Conflict($"Đơn vị tính '{name}' đã tồn tại.");
        }

        // Nếu chuyển từ Cho phép thập phân -> Chỉ số nguyên, chặn nếu đã có sản phẩm thuộc ĐVT này đang tồn lẻ
        if (entity.AllowDecimal && !request.AllowDecimal)
        {
            var stocks = await _db.Products
                .Where(p => p.ProductType.UnitId == id)
                .Select(p => p.CurrentStock)
                .ToListAsync(cancellationToken);

            if (stocks.Any(s => decimal.Truncate(s) != s))
            {
                return ServiceResult<UnitDto>.Conflict("Không thể tắt chế độ số thập phân vì đang có sản phẩm thuộc đơn vị tính này có số lượng tồn lẻ.");
            }
        }

        entity.Name = name;
        entity.AllowDecimal = request.AllowDecimal;
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        var inUse = await _db.ProductTypes.AnyAsync(pt => pt.UnitId == id, cancellationToken);
        return ServiceResult<UnitDto>.Ok(
            new UnitDto(entity.Id, entity.Code, entity.Name, entity.AllowDecimal, entity.IsActive, inUse),
            "Cập nhật đơn vị tính thành công.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được xóa đơn vị tính.");
        }

        var entity = await _db.Units.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.NotFound("Không tìm thấy đơn vị tính.");
        }

        var inUse = await _db.ProductTypes.AnyAsync(pt => pt.UnitId == id, cancellationToken);
        if (inUse)
        {
            return ServiceResult.Conflict($"Đơn vị tính '{entity.Name}' đang được gắn với Loại sản phẩm, không thể xóa vật lý.");
        }

        _db.Units.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Đã xóa đơn vị tính.");
    }
}
