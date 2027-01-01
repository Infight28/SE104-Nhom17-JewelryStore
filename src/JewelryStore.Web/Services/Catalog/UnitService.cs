using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Catalog;

public interface IUnitService
{
    Task<IReadOnlyList<UnitDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<UnitDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<ServiceResult<UnitDto>> CreateAsync(CreateUnitRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<UnitDto>> UpdateAsync(string id, UpdateUnitRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public sealed class UnitService : IUnitService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public UnitService(ApplicationDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    private IQueryable<UnitDto> Query(string? id = null) => _db.DonViTinhs.AsNoTracking()
        .Where(x => id == null || x.MaDVT == id)
        .OrderBy(x => x.MaDVT)
        .Select(x => new UnitDto(x.MaDVT, x.MaDVT, x.TenDVT, x.ChoPhepSoLe,
            _db.LoaiSanPhams.Any(t => t.MaDVT == x.MaDVT)));

    public async Task<IReadOnlyList<UnitDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Query().ToListAsync(cancellationToken);

    public async Task<ServiceResult<UnitDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var result = await Query(id.Trim()).FirstOrDefaultAsync(cancellationToken);
        return result is null
            ? ServiceResult<UnitDto>.NotFound("Không tìm thấy đơn vị tính.")
            : ServiceResult<UnitDto>.Ok(result);
    }

    public async Task<ServiceResult<UnitDto>> CreateAsync(CreateUnitRequest request, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<UnitDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());

        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 50)
            return ServiceResult<UnitDto>.Validation("Tên đơn vị tính phải có từ 1 đến 50 ký tự.");

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var createLock = await CatalogGuards.AcquireCreateLockAsync(_db, "Catalog:Create:DONVITINH", cancellationToken);
            if (!createLock.Succeeded)
                return ServiceResult<UnitDto>.Fail(createLock.ErrorCode, createLock.Errors.ToArray());

            if (await _db.DonViTinhs.AnyAsync(x => x.TenDVT.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<UnitDto>.Conflict("Tên đơn vị tính đã tồn tại.");

            var codes = await _db.DonViTinhs.Select(x => x.MaDVT).ToListAsync(cancellationToken);
            var entity = new DonViTinh
            {
                MaDVT = ValidationHelpers.GenerateNextCode("DVT", codes, 3),
                TenDVT = name,
                ChoPhepSoLe = request.AllowDecimal
            };
            _db.DonViTinhs.Add(entity);
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<UnitDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());

            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<UnitDto>.Ok(new UnitDto(entity.MaDVT, entity.MaDVT, name, entity.ChoPhepSoLe, false), "Thêm đơn vị tính thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<UnitDto>();
        }
    }

    public async Task<ServiceResult<UnitDto>> UpdateAsync(string id, UpdateUnitRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, actor, cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<UnitDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());

        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 50)
            return ServiceResult<UnitDto>.Validation("Tên đơn vị tính phải có từ 1 đến 50 ký tự.");

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var entity = await _db.DonViTinhs.FirstOrDefaultAsync(x => x.MaDVT == id.Trim(), cancellationToken);
            if (entity is null)
                return ServiceResult<UnitDto>.NotFound("Không tìm thấy đơn vị tính.");

            if (await _db.DonViTinhs.AnyAsync(x => x.MaDVT != entity.MaDVT && x.TenDVT.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<UnitDto>.Conflict("Tên đơn vị tính đã tồn tại.");

            if (entity.ChoPhepSoLe != request.AllowDecimal)
            {
                var products = _db.SanPhams.Where(p => p.LoaiSanPham.MaDVT == entity.MaDVT);
                if (await CatalogGuards.HasUnitRuleReferencesAsync(_db, products.Select(p => p.MaSP), cancellationToken)
                    || await products.AnyAsync(p => p.SoLuongTon != 0m, cancellationToken))
                    return ServiceResult<UnitDto>.Conflict("Đơn vị tính đã được dùng trong chứng từ hoặc báo cáo; không được đổi quy tắc số lượng.");

                if (!request.AllowDecimal)
                {
                    var stocks = await products.Select(p => p.SoLuongTon).ToListAsync(cancellationToken);
                    if (stocks.Any(x => decimal.Truncate(x) != x))
                        return ServiceResult<UnitDto>.Conflict("Không thể chuyển sang số nguyên khi còn sản phẩm có tồn lẻ.");
                }
            }

            var now = BackendRules.VietnamNow(_clock);
            if (!string.Equals(entity.TenDVT, name, StringComparison.Ordinal))
            {
                _db.NhatKyThayDoiQuyDinhs.Add(new NhatKyThayDoiQuyDinh
                {
                    LoaiQuyDinh = "TenDVT",
                    MaDoiTuong = entity.MaDVT,
                    GiaTriCu = entity.TenDVT,
                    GiaTriMoi = name,
                    ThoiDiemCapNhat = now,
                    MaNV_CapNhat = actor.UserId
                });
            }

            if (entity.ChoPhepSoLe != request.AllowDecimal)
            {
                _db.NhatKyThayDoiQuyDinhs.Add(new NhatKyThayDoiQuyDinh
                {
                    LoaiQuyDinh = "ChoPhepSoLe",
                    MaDoiTuong = entity.MaDVT,
                    GiaTriCu = entity.ChoPhepSoLe ? "true" : "false",
                    GiaTriMoi = request.AllowDecimal ? "true" : "false",
                    ThoiDiemCapNhat = now,
                    MaNV_CapNhat = actor.UserId
                });
            }

            var inUse = await _db.LoaiSanPhams.AnyAsync(x => x.MaDVT == entity.MaDVT, cancellationToken);
            entity.TenDVT = name;
            entity.ChoPhepSoLe = request.AllowDecimal;
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<UnitDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<UnitDto>.Ok(
                new UnitDto(entity.MaDVT, entity.MaDVT, name, entity.ChoPhepSoLe, inUse),
                "Cập nhật đơn vị tính thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<UnitDto>();
        }
    }

    public async Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return authorization;

        var entity = await _db.DonViTinhs.FirstOrDefaultAsync(x => x.MaDVT == id.Trim(), cancellationToken);
        if (entity is null)
            return ServiceResult.NotFound("Không tìm thấy đơn vị tính.");
        if (await _db.LoaiSanPhams.AnyAsync(x => x.MaDVT == entity.MaDVT, cancellationToken))
            return ServiceResult.Conflict("Đơn vị tính đang được loại sản phẩm sử dụng nên không thể xóa.");

        _db.DonViTinhs.Remove(entity);
        var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
        return saved.Succeeded ? ServiceResult.Ok("Đã xóa đơn vị tính.") : saved;
    }
}

internal static class CatalogGuards
{
    public static async Task<ServiceResult> AuthorizeWriteAsync(
        ApplicationDbContext db, ActorContext actor, CancellationToken cancellationToken)
    {
        var authorization = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
        if (!authorization.Succeeded)
            return authorization;
        return actor.EffectiveCanManageCatalog
            ? ServiceResult.Ok()
            : ServiceResult.Forbidden("Tài khoản không có quyền quản lý danh mục.");
    }

    public static async Task<bool> HasProductReferencesAsync(
        ApplicationDbContext db, IQueryable<string> productIds, CancellationToken cancellationToken) =>
        await db.CtPhieuMuaHangs.AnyAsync(x => productIds.Contains(x.MaSP), cancellationToken)
        || await db.CtPhieuBanHangs.AnyAsync(x => productIds.Contains(x.MaSP), cancellationToken)
        || await db.CtPhieuKiemKes.AnyAsync(x => productIds.Contains(x.MaSP), cancellationToken)
        || await db.BaoCaoTonKhoThangs.AnyAsync(x => productIds.Contains(x.MaSP), cancellationToken);

    public static async Task<bool> HasUnitRuleReferencesAsync(
        ApplicationDbContext db, IQueryable<string> productIds, CancellationToken cancellationToken) =>
        await db.CtPhieuMuaHangs.AnyAsync(x => productIds.Contains(x.MaSP), cancellationToken)
        || await db.CtPhieuBanHangs.AnyAsync(x => productIds.Contains(x.MaSP), cancellationToken)
        || await db.CtPhieuKiemKes.AnyAsync(x => productIds.Contains(x.MaSP), cancellationToken)
        || await db.BaoCaoTonKhoThangs.AnyAsync(
            x => productIds.Contains(x.MaSP)
                 && (x.TonDau != 0m || x.SoLuongMua != 0m || x.SoLuongBan != 0m || x.TonCuoi != 0m),
            cancellationToken);

    public static async Task<bool> HasPurchasePriceLockAsync(
        ApplicationDbContext db, string productId, decimal currentStock, CancellationToken cancellationToken) =>
        currentStock > 0m
        || await db.CtPhieuMuaHangs.AnyAsync(
            x => x.MaSP == productId && x.PhieuMuaHang.TrangThaiXuLy == "Đã duyệt", cancellationToken)
        || await db.CtPhieuBanHangs.AnyAsync(x => x.MaSP == productId, cancellationToken)
        || await db.BaoCaoTonKhoThangs.AnyAsync(
            x => x.MaSP == productId
                 && (x.TonDau != 0m || x.SoLuongMua != 0m || x.SoLuongBan != 0m || x.TonCuoi != 0m),
            cancellationToken);

    public static bool IsMoneyInRange(decimal value) => value >= 0m && value <= ValidationHelpers.MaxMoney;

    public static async Task<ServiceResult> AcquireCreateLockAsync(
        ApplicationDbContext db, string resourceName, CancellationToken cancellationToken)
    {
        if (!db.Database.IsSqlServer())
            return ServiceResult.Ok();

        var resultParam = new SqlParameter("@Result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var resourceParam = new SqlParameter("@Resource", SqlDbType.NVarChar, 255) { Value = resourceName };
        await db.Database.ExecuteSqlRawAsync(
            "EXEC @Result = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;",
            [resultParam, resourceParam],
            cancellationToken);
        return resultParam.Value is int code && code >= 0
            ? ServiceResult.Ok()
            : ServiceResult.Conflict("Hệ thống đang xử lý thao tác tạo danh mục khác. Vui lòng thử lại.");
    }

    public static bool IsRenamed(string currentName, string newName) =>
        !string.Equals(currentName.Trim(), newName, StringComparison.OrdinalIgnoreCase);

    public static ServiceResult<T> WriteConflict<T>() =>
        ServiceResult<T>.Conflict("Dữ liệu đã thay đổi hoặc đang được sử dụng. Vui lòng tải lại và thử lại.");

    public static async Task<ServiceResult> SaveAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return ServiceResult.Ok();
        }
        catch (Exception exception) when (exception is DbUpdateException || DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Conflict("Dữ liệu đã thay đổi hoặc đang được sử dụng. Vui lòng tải lại và thử lại.");
        }
    }
}
