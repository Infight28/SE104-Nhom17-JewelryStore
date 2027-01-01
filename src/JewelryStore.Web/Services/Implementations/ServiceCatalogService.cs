using System.Data;
using System.Globalization;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

public sealed class ServiceCatalogService(
    ApplicationDbContext db, ICurrentUserAccessor currentUser, IClock clock) : IServiceCatalogService
{
    private const decimal MaxMoney = 99999999999999999.99m;
    private const string DuplicateNameMessage = "Tên dịch vụ đã tồn tại.";
    private const string ConflictMessage = "Dữ liệu đã thay đổi hoặc đang được sử dụng. Vui lòng tải lại và thử lại.";

    public async Task<ServiceResult<IReadOnlyList<ServiceTypeDto>>> SearchAsync(ServiceTypeFilterRequest? filter = null, CancellationToken ct = default)
    {
        var access = await AccessAsync(false, ct);
        if (!access.Succeeded)
            return ServiceResult<IReadOnlyList<ServiceTypeDto>>.Fail(access.ErrorCode, access.Errors.ToArray());
        var query = db.DichVus.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter?.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(x => x.MaDichVu.Contains(keyword) || x.TenDichVu.Contains(keyword));
        }
        if (filter?.IsActive is { } active)
            query = query.Where(x => (x.TinhTrang == "Đang hoạt động") == active);
        var rows = await query.OrderBy(x => x.MaDichVu).Select(x => new ServiceTypeDto(
            x.MaDichVu, x.TenDichVu, x.DonGiaCoBan, x.TinhTrang == "Đang hoạt động",
            db.CtPhieuDichVus.Any(l => l.MaDichVu == x.MaDichVu))).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<ServiceTypeDto>>.Ok(rows);
    }

    public async Task<ServiceResult<ServiceTypeDto>> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var access = await AccessAsync(false, ct);
        if (!access.Succeeded)
            return ServiceResult<ServiceTypeDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        var code = id?.Trim() ?? string.Empty;
        var row = await db.DichVus.AsNoTracking().Where(x => x.MaDichVu == code)
            .Select(x => new ServiceTypeDto(x.MaDichVu, x.TenDichVu, x.DonGiaCoBan,
                x.TinhTrang == "Đang hoạt động", db.CtPhieuDichVus.Any(l => l.MaDichVu == x.MaDichVu)))
            .SingleOrDefaultAsync(ct);
        return row is null
            ? ServiceResult<ServiceTypeDto>.NotFound("Không tìm thấy dịch vụ.")
            : ServiceResult<ServiceTypeDto>.Ok(row);
    }

    public async Task<ServiceResult<ServiceTypeDto>> CreateAsync(CreateServiceTypeRequest request, CancellationToken ct = default)
    {
        var access = await AccessAsync(true, ct);
        if (!access.Succeeded)
            return ServiceResult<ServiceTypeDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        var validation = Validate(request.Name, request.BasicPrice);
        if (!validation.Succeeded)
            return ServiceResult<ServiceTypeDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var nameLock = await CatalogGuards.AcquireCreateLockAsync(db, "Catalog:Create:DICHVU", ct);
            if (!nameLock.Succeeded)
                return ServiceResult<ServiceTypeDto>.Fail(nameLock.ErrorCode, nameLock.Errors.ToArray());
            var name = request.Name.Trim();
            if (await db.DichVus.AnyAsync(x => x.TenDichVu.ToLower() == name.ToLower(), ct))
                return ServiceResult<ServiceTypeDto>.Conflict(DuplicateNameMessage);
            // Mã cũ do người dùng tự đặt (không theo dạng DV + số) được giữ nguyên và không ảnh hưởng số thứ tự.
            var codes = (await db.DichVus.Select(x => x.MaDichVu).ToListAsync(ct)).Where(IsGeneratedCode);
            var entity = new DichVu
            {
                MaDichVu = ValidationHelpers.GenerateNextCode("DV", codes, 3), TenDichVu = name,
                DonGiaCoBan = ValidationHelpers.RoundMoney(request.BasicPrice), TinhTrang = "Đang hoạt động"
            };
            db.DichVus.Add(entity);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return ServiceResult<ServiceTypeDto>.Ok(Map(entity, false), "Đã thêm dịch vụ.");
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<ServiceTypeDto>.Conflict(ConflictMessage);
        }
    }

    public async Task<ServiceResult<ServiceTypeDto>> UpdateAsync(string id, UpdateServiceTypeRequest request, CancellationToken ct = default)
    {
        var access = await AccessAsync(true, ct);
        if (!access.Succeeded)
            return ServiceResult<ServiceTypeDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        var validation = Validate(request.Name, request.BasicPrice);
        if (!validation.Succeeded)
            return ServiceResult<ServiceTypeDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());
        var code = id?.Trim() ?? string.Empty;

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var nameLock = await CatalogGuards.AcquireCreateLockAsync(db, "Catalog:Create:DICHVU", ct);
            if (!nameLock.Succeeded)
                return ServiceResult<ServiceTypeDto>.Fail(nameLock.ErrorCode, nameLock.Errors.ToArray());
            var entity = await LockedTypeAsync(code, ct);
            if (entity is null)
                return ServiceResult<ServiceTypeDto>.NotFound("Không tìm thấy dịch vụ.");
            code = entity.MaDichVu;
            var price = ValidationHelpers.RoundMoney(request.BasicPrice);
            // Dữ liệu cũ có thể đã trùng tên: chỉ chặn khi đổi tên để vẫn sửa được các thông tin khác.
            var name = request.Name.Trim();
            if (CatalogGuards.IsRenamed(entity.TenDichVu, name)
                && await db.DichVus.AnyAsync(x => x.MaDichVu != code && x.TenDichVu.ToLower() == name.ToLower(), ct))
                return ServiceResult<ServiceTypeDto>.Conflict(DuplicateNameMessage);
            var status = request.IsActive ? "Đang hoạt động" : "Ngừng hoạt động";
            var inUse = await db.CtPhieuDichVus.AnyAsync(x => x.MaDichVu == code, ct);
            if (entity.DonGiaCoBan != price)
                AddAudit("DonGiaCoBan", code, entity.DonGiaCoBan, price, null);
            await db.DichVus.Where(x => x.MaDichVu == code).ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.TenDichVu, name)
                .SetProperty(x => x.DonGiaCoBan, price)
                .SetProperty(x => x.TinhTrang, status), ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return ServiceResult<ServiceTypeDto>.Ok(new(code, name, price, request.IsActive, inUse), "Đã cập nhật dịch vụ.");
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<ServiceTypeDto>.Conflict(ConflictMessage);
        }
    }

    public async Task<ServiceResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        var access = await AccessAsync(true, ct);
        if (!access.Succeeded) return access;
        var code = id?.Trim() ?? string.Empty;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (await LockedTypeAsync(code, ct) is null)
                return ServiceResult.NotFound("Không tìm thấy dịch vụ.");
            if (await db.CtPhieuDichVus.AnyAsync(x => x.MaDichVu == code, ct))
                return ServiceResult.Conflict("Dịch vụ đã có trên phiếu nên không thể xóa; hãy chuyển sang Ngừng hoạt động.");
            await db.DichVus.Where(x => x.MaDichVu == code).ExecuteDeleteAsync(ct);
            await transaction.CommitAsync(ct);
            return ServiceResult.Ok("Đã xóa dịch vụ chưa được sử dụng.");
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult.Conflict(ConflictMessage);
        }
    }

    public async Task<ServiceResult<ServiceSettingsDto>> GetSettingsAsync(CancellationToken ct = default)
    {
        var access = await AccessAsync(false, ct);
        if (!access.Succeeded)
            return ServiceResult<ServiceSettingsDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        var setting = await db.ThamSos.AsNoTracking().SingleOrDefaultAsync(x => x.MaThamSo == 1, ct);
        return setting is null
            ? ServiceResult<ServiceSettingsDto>.Conflict("Chưa khởi tạo bản ghi THAMSO theo migrations của Database chung.")
            : ServiceResult<ServiceSettingsDto>.Ok(new(setting.TiLeTraTruoc));
    }

    public async Task<ServiceResult<ServiceSettingsDto>> UpdateSettingsAsync(UpdateServiceSettingsRequest request, CancellationToken ct = default)
    {
        var access = await SettingsAccessAsync(ct);
        if (!access.Succeeded)
            return ServiceResult<ServiceSettingsDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        var ratio = request.MinimumPrepaymentRatio;
        if (ratio < 0m || ratio > 1m || decimal.Round(ratio, 4) != ratio)
            return ServiceResult<ServiceSettingsDto>.Validation("Tỷ lệ phải từ 0 đến 1, tối đa 4 chữ số thập phân; nhập 0.70 cho 70%.");
        var note = NormalizeOptionalText(request.Note);
        if (note?.Length > 255)
            return ServiceResult<ServiceSettingsDto>.Validation("Ghi chú tối đa 255 ký tự.");

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var settingQuery = db.Database.IsSqlServer()
                ? db.ThamSos.FromSqlRaw("SELECT * FROM [THAMSO] WITH (UPDLOCK, HOLDLOCK) WHERE [MaThamSo] = 1")
                : db.ThamSos.Where(x => x.MaThamSo == 1);
            var setting = await settingQuery.AsNoTracking().SingleOrDefaultAsync(ct);
            if (setting is null)
                return ServiceResult<ServiceSettingsDto>.Conflict("Chưa khởi tạo bản ghi THAMSO theo migrations của Database chung.");
            if (setting.TiLeTraTruoc != ratio)
            {
                AddAudit("TiLeTraTruoc", "THAMSO:1", setting.TiLeTraTruoc, ratio, note);
                await db.ThamSos.Where(x => x.MaThamSo == 1)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.TiLeTraTruoc, ratio), ct);
                await db.SaveChangesAsync(ct);
            }
            await transaction.CommitAsync(ct);
            return ServiceResult<ServiceSettingsDto>.Ok(new(ratio), "Đã cập nhật tỷ lệ cho phiếu dịch vụ mới.");
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<ServiceSettingsDto>.Conflict(ConflictMessage);
        }
    }

    private async Task<ServiceResult> AccessAsync(bool write, CancellationToken ct)
    {
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, ct);
        if (!access.Succeeded) return access;
        return !write || actor.EffectiveCanManageCatalog
            ? ServiceResult.Ok() : ServiceResult.Forbidden("Bạn không có quyền thay đổi danh mục dịch vụ.");
    }

    // Quy định khác với danh mục: không cấp được cho nhân viên.
    private async Task<ServiceResult> SettingsAccessAsync(CancellationToken ct)
    {
        var access = await AccessAsync(false, ct);
        if (!access.Succeeded) return access;
        return currentUser.GetCurrentUser().EffectiveCanManageSettings
            ? ServiceResult.Ok() : ServiceResult.Forbidden("Chỉ quản lý được thay đổi quy định.");
    }

    private static bool IsGeneratedCode(string code) =>
        code.Length is > 2 and <= 11 && code.StartsWith("DV", StringComparison.OrdinalIgnoreCase)
        && code.Skip(2).All(char.IsAsciiDigit);

    private Task<DichVu?> LockedTypeAsync(string code, CancellationToken ct) => db.DichVus
        .FromSqlInterpolated($"SELECT * FROM [DICHVU] WITH (UPDLOCK, HOLDLOCK) WHERE [MaDichVu] = {code}")
        .AsNoTracking().SingleOrDefaultAsync(ct);

    private void AddAudit(string kind, string code, decimal oldValue, decimal newValue, string? note) =>
        db.NhatKyThayDoiQuyDinhs.Add(new NhatKyThayDoiQuyDinh
        {
            LoaiQuyDinh = kind, MaDoiTuong = code,
            GiaTriCu = oldValue.ToString(CultureInfo.InvariantCulture),
            GiaTriMoi = newValue.ToString(CultureInfo.InvariantCulture),
            ThoiDiemCapNhat = BackendRules.VietnamNow(clock),
            MaNV_CapNhat = currentUser.GetCurrentUser().UserId, GhiChu = note
        });

    private static ServiceResult Validate(string? name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
            return ServiceResult.Validation("Tên dịch vụ phải có từ 1 đến 150 ký tự.");
        if (price < 0m || price > MaxMoney || ValidationHelpers.RoundMoney(price) != price)
            return ServiceResult.Validation("Đơn giá cơ bản phải không âm, tối đa 2 chữ số thập phân và nằm trong giới hạn lưu trữ.");
        return ServiceResult.Ok();
    }

    private static string? NormalizeOptionalText(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    private static ServiceTypeDto Map(DichVu entity, bool inUse) => new(
        entity.MaDichVu, entity.TenDichVu, entity.DonGiaCoBan, entity.TinhTrang == "Đang hoạt động", inUse);

    private static bool IsWriteConflict(Exception exception)
    {
        if (DatabaseWriteConflicts.IsWriteConflict(exception)) return true;
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 547 or 3960 }) return true;
        }
        return false;
    }
}
