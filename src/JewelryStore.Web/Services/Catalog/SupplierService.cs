using System.Data;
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
    Task<ServiceResult<SupplierDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SupplierDto>> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<SupplierDto>> UpdateAsync(string id, UpdateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public sealed class SupplierService : ISupplierService
{
    private const string DuplicateNameMessage = "Tên nhà cung cấp đã tồn tại.";
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;

    public SupplierService(ApplicationDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
    }

    private IQueryable<SupplierDto> Project(IQueryable<NhaCungCap> query) => query.OrderBy(x => x.MaNCC)
        .Select(x => new SupplierDto(x.MaNCC, x.MaNCC, x.TenNCC, x.DiaChi, x.SoDienThoai,
            x.TinhTrang == "Đang hợp tác",
            _db.PhieuMuaHangs.Any(p => p.MaNCC == x.MaNCC)));

    public async Task<IReadOnlyList<SupplierDto>> SearchAsync(SupplierFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var query = _db.NhaCungCaps.AsNoTracking().AsQueryable();
        if (filter?.IsActive is bool isActive)
        {
            var status = isActive ? "Đang hợp tác" : "Ngừng hợp tác";
            query = query.Where(x => x.TinhTrang == status);
        }
        if (!string.IsNullOrWhiteSpace(filter?.Keyword))
        {
            var keyword = filter.Keyword.Trim().ToLower();
            var digits = ValidationHelpers.PhoneSearchDigits(filter.Keyword);
            query = query.Where(x => x.MaNCC.ToLower().Contains(keyword)
                || x.TenNCC.ToLower().Contains(keyword)
                || (x.SoDienThoai != null && (x.SoDienThoai.Contains(keyword)
                    || (digits != "" && x.SoDienThoai.Contains(digits)))));
        }
        return await Project(query).ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<SupplierDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var dto = await Project(_db.NhaCungCaps.AsNoTracking().Where(x => x.MaNCC == id.Trim()))
            .FirstOrDefaultAsync(cancellationToken);
        return dto is null
            ? ServiceResult<SupplierDto>.NotFound("Không tìm thấy nhà cung cấp.")
            : ServiceResult<SupplierDto>.Ok(dto);
    }

    public async Task<ServiceResult<SupplierDto>> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<SupplierDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());
        var validation = Validate(request);
        if (!validation.Succeeded)
            return ServiceResult<SupplierDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var createLock = await CatalogGuards.AcquireCreateLockAsync(_db, "Catalog:Create:NHACUNGCAP", cancellationToken);
            if (!createLock.Succeeded)
                return ServiceResult<SupplierDto>.Fail(createLock.ErrorCode, createLock.Errors.ToArray());

            var name = request.Name.Trim();
            if (await _db.NhaCungCaps.AnyAsync(x => x.TenNCC.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<SupplierDto>.Conflict(DuplicateNameMessage);

            var codes = await _db.NhaCungCaps.Select(x => x.MaNCC).ToListAsync(cancellationToken);
            var entity = new NhaCungCap
            {
                MaNCC = ValidationHelpers.GenerateNextCode("NCC", codes, 3),
                TenNCC = name,
                DiaChi = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(request.Phone) ? null : ValidationHelpers.NormalizePhone(request.Phone),
                TinhTrang = request.IsActive ? "Đang hợp tác" : "Ngừng hợp tác"
            };
            _db.NhaCungCaps.Add(entity);
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<SupplierDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());

            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<SupplierDto>.Ok(Map(entity, false), "Thêm nhà cung cấp thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<SupplierDto>();
        }
    }

    public async Task<ServiceResult<SupplierDto>> UpdateAsync(string id, UpdateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<SupplierDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());
        var validation = Validate(request);
        if (!validation.Succeeded)
            return ServiceResult<SupplierDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var nameLock = await CatalogGuards.AcquireCreateLockAsync(_db, "Catalog:Create:NHACUNGCAP", cancellationToken);
            if (!nameLock.Succeeded)
                return ServiceResult<SupplierDto>.Fail(nameLock.ErrorCode, nameLock.Errors.ToArray());

            var entity = await _db.NhaCungCaps.FirstOrDefaultAsync(x => x.MaNCC == id.Trim(), cancellationToken);
            if (entity is null)
                return ServiceResult<SupplierDto>.NotFound("Không tìm thấy nhà cung cấp.");

            // Dữ liệu cũ có thể đã trùng tên: chỉ chặn khi đổi tên để vẫn sửa được các thông tin khác.
            var name = request.Name.Trim();
            if (CatalogGuards.IsRenamed(entity.TenNCC, name)
                && await _db.NhaCungCaps.AnyAsync(x => x.MaNCC != entity.MaNCC && x.TenNCC.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<SupplierDto>.Conflict(DuplicateNameMessage);

            var hasReferences = await _db.PhieuMuaHangs.AnyAsync(x => x.MaNCC == entity.MaNCC, cancellationToken);
            entity.TenNCC = name;
            entity.DiaChi = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
            entity.SoDienThoai = string.IsNullOrWhiteSpace(request.Phone) ? null : ValidationHelpers.NormalizePhone(request.Phone);
            entity.TinhTrang = request.IsActive ? "Đang hợp tác" : "Ngừng hợp tác";
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<SupplierDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());

            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<SupplierDto>.Ok(Map(entity, hasReferences), "Cập nhật nhà cung cấp thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<SupplierDto>();
        }
    }

    public async Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return authorization;

        var entity = await _db.NhaCungCaps.FirstOrDefaultAsync(x => x.MaNCC == id.Trim(), cancellationToken);
        if (entity is null)
            return ServiceResult.NotFound("Không tìm thấy nhà cung cấp.");
        if (await _db.PhieuMuaHangs.AnyAsync(x => x.MaNCC == entity.MaNCC, cancellationToken))
            return ServiceResult.Conflict("Nhà cung cấp đã có phiếu mua nên không thể xóa; hãy chuyển sang Ngừng hợp tác.");

        _db.NhaCungCaps.Remove(entity);
        var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
        return saved.Succeeded ? ServiceResult.Ok("Đã xóa nhà cung cấp.") : saved;
    }

    private static ServiceResult Validate(CreateSupplierRequest request)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 150)
            return ServiceResult.Validation("Tên nhà cung cấp phải có từ 1 đến 150 ký tự.");
        if ((request.Address?.Trim().Length ?? 0) > 255)
            return ServiceResult.Validation("Địa chỉ nhà cung cấp tối đa 255 ký tự.");
        if ((request.Phone?.Trim().Length ?? 0) > 20 || !ValidationHelpers.IsValidVietnamPhone(request.Phone, required: false))
            return ServiceResult.Validation("Số điện thoại nhà cung cấp không hợp lệ.");
        return ServiceResult.Ok();
    }

    private static SupplierDto Map(NhaCungCap entity, bool hasReferences) => new(
        entity.MaNCC, entity.MaNCC, entity.TenNCC, entity.DiaChi, entity.SoDienThoai,
        entity.TinhTrang == "Đang hợp tác", hasReferences);
}
