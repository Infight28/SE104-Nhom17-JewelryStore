using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Catalog;

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierDto>> SearchAsync(SupplierFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<SupplierDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SupplierDto>> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<SupplierDto>> UpdateAsync(int id, UpdateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class SupplierService : ISupplierService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public SupplierService(ISalesInventoryDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SupplierDto>> SearchAsync(SupplierFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Suppliers.AsNoTracking().AsQueryable();

        if (filter is not null)
        {
            if (filter.IsActive.HasValue)
            {
                query = query.Where(s => s.IsActive == filter.IsActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.Trim().ToLower();
                var phoneDigits = ValidationHelpers.NormalizePhone(filter.Keyword);
                query = query.Where(s =>
                    s.Code.ToLower().Contains(kw) ||
                    s.Name.ToLower().Contains(kw) ||
                    s.Phone.ToLower().Contains(kw) ||
                    (!string.IsNullOrEmpty(phoneDigits) && s.NormalizedPhone.Contains(phoneDigits)));
            }
        }

        return await query
            .OrderBy(s => s.Code)
            .Select(s => new SupplierDto(
                s.Id,
                s.Code,
                s.Name,
                s.Address,
                s.Phone,
                s.IsActive,
                s.PurchaseReceipts.Any()))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<SupplierDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var dto = await _db.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SupplierDto(
                s.Id,
                s.Code,
                s.Name,
                s.Address,
                s.Phone,
                s.IsActive,
                s.PurchaseReceipts.Any()))
            .FirstOrDefaultAsync(cancellationToken);

        return dto is null
            ? ServiceResult<SupplierDto>.NotFound("Không tìm thấy nhà cung cấp.")
            : ServiceResult<SupplierDto>.Ok(dto);
    }

    public async Task<ServiceResult<SupplierDto>> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<SupplierDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được thêm nhà cung cấp.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<SupplierDto>.Validation("Tên nhà cung cấp là bắt buộc.");
        }

        if (!ValidationHelpers.IsValidVietnamPhone(request.Phone, required: true))
        {
            return ServiceResult<SupplierDto>.Validation("Số điện thoại nhà cung cấp không hợp lệ (cần 10–11 chữ số Việt Nam, bắt đầu bằng 0 hoặc +84).");
        }

        var nameLower = name.ToLower();
        if (await _db.Suppliers.AnyAsync(s => s.Name.ToLower() == nameLower, cancellationToken))
        {
            return ServiceResult<SupplierDto>.Conflict($"Nhà cung cấp '{name}' đã tồn tại.");
        }

        var existingCodes = await _db.Suppliers.Select(s => s.Code).ToListAsync(cancellationToken);
        var entity = new Supplier
        {
            Code = ValidationHelpers.GenerateNextCode("NCC", existingCodes, 3),
            Name = name,
            Address = request.Address?.Trim(),
            Phone = request.Phone.Trim(),
            NormalizedPhone = ValidationHelpers.NormalizePhone(request.Phone),
            IsActive = request.IsActive,
            CreatedAt = _clock.UtcNow
        };

        _db.Suppliers.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<SupplierDto>.Ok(
            new SupplierDto(entity.Id, entity.Code, entity.Name, entity.Address, entity.Phone, entity.IsActive, false),
            "Thêm nhà cung cấp thành công.");
    }

    public async Task<ServiceResult<SupplierDto>> UpdateAsync(int id, UpdateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult<SupplierDto>.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được sửa nhà cung cấp.");
        }

        var entity = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<SupplierDto>.NotFound("Không tìm thấy nhà cung cấp.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<SupplierDto>.Validation("Tên nhà cung cấp là bắt buộc.");
        }

        if (!ValidationHelpers.IsValidVietnamPhone(request.Phone, required: true))
        {
            return ServiceResult<SupplierDto>.Validation("Số điện thoại nhà cung cấp không hợp lệ (cần 10–11 chữ số Việt Nam, bắt đầu bằng 0 hoặc +84).");
        }

        var nameLower = name.ToLower();
        if (await _db.Suppliers.AnyAsync(s => s.Id != id && s.Name.ToLower() == nameLower, cancellationToken))
        {
            return ServiceResult<SupplierDto>.Conflict($"Nhà cung cấp '{name}' đã tồn tại.");
        }

        entity.Name = name;
        entity.Address = request.Address?.Trim();
        entity.Phone = request.Phone.Trim();
        entity.NormalizedPhone = ValidationHelpers.NormalizePhone(request.Phone);
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        var hasTx = await _db.PurchaseReceipts.AnyAsync(r => r.SupplierId == id, cancellationToken);
        return ServiceResult<SupplierDto>.Ok(
            new SupplierDto(entity.Id, entity.Code, entity.Name, entity.Address, entity.Phone, entity.IsActive, hasTx),
            "Cập nhật nhà cung cấp thành công.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được xóa nhà cung cấp.");
        }

        var entity = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.NotFound("Không tìm thấy nhà cung cấp.");
        }

        if (await _db.PurchaseReceipts.AnyAsync(r => r.SupplierId == id, cancellationToken))
        {
            return ServiceResult.Conflict($"Nhà cung cấp '{entity.Code} - {entity.Name}' đã phát sinh phiếu mua hàng nên không thể xóa vật lý. Hãy chuyển sang Ngừng hợp tác.");
        }

        _db.Suppliers.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Đã xóa nhà cung cấp.");
    }
}
