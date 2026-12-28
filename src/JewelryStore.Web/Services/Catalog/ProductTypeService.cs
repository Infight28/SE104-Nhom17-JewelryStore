using System.Data;
using System.Globalization;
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
    Task<ServiceResult<ProductTypeDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductTypeDto>> CreateAsync(CreateProductTypeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductTypeDto>> UpdateAsync(string id, UpdateProductTypeRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public sealed class ProductTypeService : IProductTypeService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public ProductTypeService(ApplicationDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    private IQueryable<ProductTypeDto> Query(string? id = null) => _db.LoaiSanPhams.AsNoTracking()
        .Where(x => id == null || x.MaLoaiSP == id)
        .OrderBy(x => x.MaLoaiSP)
        .Select(x => new ProductTypeDto(
            x.MaLoaiSP, x.MaLoaiSP, x.TenLoaiSP, x.MaDVT, x.DonViTinh.TenDVT,
            x.DonViTinh.ChoPhepSoLe, x.PhanTramLoiNhuan,
            _db.SanPhams.Any(p => p.MaLoaiSP == x.MaLoaiSP)));

    public async Task<IReadOnlyList<ProductTypeDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Query().ToListAsync(cancellationToken);

    public async Task<ServiceResult<ProductTypeDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var dto = await Query(id.Trim()).FirstOrDefaultAsync(cancellationToken);
        return dto is null
            ? ServiceResult<ProductTypeDto>.NotFound("Không tìm thấy loại sản phẩm.")
            : ServiceResult<ProductTypeDto>.Ok(dto);
    }

    public async Task<ServiceResult<ProductTypeDto>> CreateAsync(CreateProductTypeRequest request, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<ProductTypeDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());

        var validation = Validate(request);
        if (!validation.Succeeded)
            return ServiceResult<ProductTypeDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());

        var name = request.Name.Trim();
        var unitId = request.UnitId.Trim();
        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var createLock = await CatalogGuards.AcquireCreateLockAsync(_db, "Catalog:Create:LOAISANPHAM", cancellationToken);
            if (!createLock.Succeeded)
                return ServiceResult<ProductTypeDto>.Fail(createLock.ErrorCode, createLock.Errors.ToArray());

            var unit = await _db.DonViTinhs.FirstOrDefaultAsync(x => x.MaDVT == unitId, cancellationToken);
            if (unit is null)
                return ServiceResult<ProductTypeDto>.Validation("Đơn vị tính không tồn tại.");
            if (await _db.LoaiSanPhams.AnyAsync(x => x.TenLoaiSP.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<ProductTypeDto>.Conflict("Tên loại sản phẩm đã tồn tại.");

            var codes = await _db.LoaiSanPhams.Select(x => x.MaLoaiSP).ToListAsync(cancellationToken);
            var entity = new LoaiSanPham
            {
                MaLoaiSP = ValidationHelpers.GenerateNextCode("LSP", codes, 3),
                TenLoaiSP = name,
                MaDVT = unit.MaDVT,
                DonViTinh = unit,
                PhanTramLoiNhuan = request.ProfitRate
            };
            _db.LoaiSanPhams.Add(entity);
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<ProductTypeDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());

            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ProductTypeDto>.Ok(Map(entity, false), "Thêm loại sản phẩm thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<ProductTypeDto>();
        }
    }

    public async Task<ServiceResult<ProductTypeDto>> UpdateAsync(string id, UpdateProductTypeRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, actor, cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<ProductTypeDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());

        var validation = Validate(request);
        if (!validation.Succeeded)
            return ServiceResult<ProductTypeDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var entity = await _db.LoaiSanPhams.Include(x => x.DonViTinh)
                .FirstOrDefaultAsync(x => x.MaLoaiSP == id.Trim(), cancellationToken);
            if (entity is null)
                return ServiceResult<ProductTypeDto>.NotFound("Không tìm thấy loại sản phẩm.");

            var name = request.Name.Trim();
            if (await _db.LoaiSanPhams.AnyAsync(x => x.MaLoaiSP != entity.MaLoaiSP && x.TenLoaiSP.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<ProductTypeDto>.Conflict("Tên loại sản phẩm đã tồn tại.");

            var unit = await _db.DonViTinhs.FirstOrDefaultAsync(x => x.MaDVT == request.UnitId.Trim(), cancellationToken);
            if (unit is null)
                return ServiceResult<ProductTypeDto>.Validation("Đơn vị tính không tồn tại.");

            var products = _db.SanPhams.Where(x => x.MaLoaiSP == entity.MaLoaiSP);
            if (unit.MaDVT != entity.MaDVT)
            {
                if (await CatalogGuards.HasUnitRuleReferencesAsync(_db, products.Select(x => x.MaSP), cancellationToken)
                    || await products.AnyAsync(x => x.SoLuongTon != 0m, cancellationToken))
                    return ServiceResult<ProductTypeDto>.Conflict("Không được đổi đơn vị của loại sản phẩm đã có tồn hoặc được dùng trong chứng từ, báo cáo.");
            }

            if (entity.PhanTramLoiNhuan != request.ProfitRate)
            {
                var productPrices = await products.Select(x => x.DonGiaMua).ToListAsync(cancellationToken);
                if (productPrices.Any(price => !ValidationHelpers.TryCalculateSellingPrice(price, request.ProfitRate, out _)))
                    return ServiceResult<ProductTypeDto>.Validation("Tỷ lệ lợi nhuận mới làm giá bán của sản phẩm thuộc loại này vượt giới hạn lưu trữ cho phép.");
            }

            var now = BackendRules.VietnamNow(_clock);
            if (!string.Equals(entity.TenLoaiSP, name, StringComparison.Ordinal))
            {
                _db.NhatKyThayDoiQuyDinhs.Add(new NhatKyThayDoiQuyDinh
                {
                    LoaiQuyDinh = "TenLoaiSP",
                    MaDoiTuong = entity.MaLoaiSP,
                    GiaTriCu = entity.TenLoaiSP,
                    GiaTriMoi = name,
                    ThoiDiemCapNhat = now,
                    MaNV_CapNhat = actor.UserId
                });
            }

            if (!string.Equals(entity.MaDVT, unit.MaDVT, StringComparison.Ordinal))
            {
                _db.NhatKyThayDoiQuyDinhs.Add(new NhatKyThayDoiQuyDinh
                {
                    LoaiQuyDinh = "MaDVT",
                    MaDoiTuong = entity.MaLoaiSP,
                    GiaTriCu = entity.MaDVT,
                    GiaTriMoi = unit.MaDVT,
                    ThoiDiemCapNhat = now,
                    MaNV_CapNhat = actor.UserId
                });
            }

            if (entity.PhanTramLoiNhuan != request.ProfitRate)
            {
                _db.NhatKyThayDoiQuyDinhs.Add(new NhatKyThayDoiQuyDinh
                {
                    LoaiQuyDinh = "PhanTramLoiNhuan",
                    MaDoiTuong = entity.MaLoaiSP,
                    GiaTriCu = entity.PhanTramLoiNhuan.ToString(CultureInfo.InvariantCulture),
                    GiaTriMoi = request.ProfitRate.ToString(CultureInfo.InvariantCulture),
                    ThoiDiemCapNhat = now,
                    MaNV_CapNhat = actor.UserId
                });
            }

            var inUse = await products.AnyAsync(cancellationToken);
            entity.TenLoaiSP = name;
            entity.MaDVT = unit.MaDVT;
            entity.DonViTinh = unit;
            entity.PhanTramLoiNhuan = request.ProfitRate;
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<ProductTypeDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());

            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ProductTypeDto>.Ok(Map(entity, inUse), "Cập nhật loại sản phẩm thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<ProductTypeDto>();
        }
    }

    public async Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return authorization;

        var entity = await _db.LoaiSanPhams.FirstOrDefaultAsync(x => x.MaLoaiSP == id.Trim(), cancellationToken);
        if (entity is null)
            return ServiceResult.NotFound("Không tìm thấy loại sản phẩm.");
        if (await _db.SanPhams.AnyAsync(x => x.MaLoaiSP == entity.MaLoaiSP, cancellationToken))
            return ServiceResult.Conflict("Loại sản phẩm đang có sản phẩm liên kết nên không thể xóa.");

        _db.LoaiSanPhams.Remove(entity);
        var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
        return saved.Succeeded ? ServiceResult.Ok("Đã xóa loại sản phẩm.") : saved;
    }

    private static ServiceResult Validate(CreateProductTypeRequest request)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 100)
            return ServiceResult.Validation("Tên loại sản phẩm phải có từ 1 đến 100 ký tự.");
        if (string.IsNullOrWhiteSpace(request.UnitId) || request.UnitId.Trim().Length > 20)
            return ServiceResult.Validation("Mã đơn vị tính không hợp lệ.");
        if (request.ProfitRate < 0m || request.ProfitRate > 999.999999m
            || decimal.Round(request.ProfitRate, 6) != request.ProfitRate)
            return ServiceResult.Validation("Tỷ lệ lợi nhuận phải từ 0 đến 999.999999, tối đa 6 chữ số thập phân; nhập 0.10 cho 10%.");
        return ServiceResult.Ok();
    }

    private static ProductTypeDto Map(LoaiSanPham entity, bool inUse) => new(
        entity.MaLoaiSP, entity.MaLoaiSP, entity.TenLoaiSP, entity.MaDVT,
        entity.DonViTinh.TenDVT, entity.DonViTinh.ChoPhepSoLe, entity.PhanTramLoiNhuan, inUse);
}
