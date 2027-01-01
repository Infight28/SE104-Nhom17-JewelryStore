using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

public sealed class StocktakeService(ApplicationDbContext db, IPeriodLockChecker periodLock,
    ICurrentUserAccessor currentUser, IClock clock) : IStocktakeService
{
    private const string Pending = "Chờ xác nhận";
    private const string Confirmed = "Đã xác nhận";
    private const string Rejected = "Từ chối";
    private const decimal MaxQuantity = 999999999999999.999m;

    public async Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken cancellationToken = default)
    {
        var access = await CheckWriterAsync(cancellationToken);
        return access.Succeeded ? ServiceResult<string>.Ok(ValidationHelpers.CreateVoucherCode("KK")) : Failure<string>(access);
    }

    public async Task<ServiceResult<IReadOnlyList<StocktakeDto>>> SearchAsync(
        StocktakeFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var access = await BackendRules.ValidateActorAsync(db, currentUser.GetCurrentUser(), cancellationToken);
        if (!access.Succeeded) return Failure<IReadOnlyList<StocktakeDto>>(access);
        if (filter?.FromDate is { } fromDate && filter.ToDate is { } toDate && fromDate > toDate)
            return ServiceResult<IReadOnlyList<StocktakeDto>>.Validation("Từ ngày không được lớn hơn Đến ngày.");
        var query = Query();
        if (!string.IsNullOrWhiteSpace(filter?.Query))
        {
            var keyword = filter.Query.Trim();
            query = query.Where(x => x.SoPhieuKK.Contains(keyword) || x.NguoiKiemKe.TenNV.Contains(keyword)
                || (x.GhiChu != null && x.GhiChu.Contains(keyword)));
        }
        if (!string.IsNullOrWhiteSpace(filter?.ConfirmationStatus))
        {
            var status = filter.ConfirmationStatus.Trim();
            if (status is not (Pending or Confirmed or Rejected))
                return ServiceResult<IReadOnlyList<StocktakeDto>>.Validation("Trạng thái xác nhận kiểm kê không hợp lệ.");
            query = query.Where(x => x.TrangThaiXacNhan == status);
        }
        if (filter?.FromDate is { } from) query = query.Where(x => x.NgayKiemKe >= from.ToDateTime(TimeOnly.MinValue));
        if (filter?.ToDate is { } to && to < DateOnly.MaxValue)
        {
            var endExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.NgayKiemKe < endExclusive);
        }
        var rows = await query.OrderByDescending(x => x.NgayKiemKe).ThenBy(x => x.SoPhieuKK).ToListAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<StocktakeDto>>.Ok(rows.Select(Map).ToList());
    }

    public async Task<ServiceResult<StocktakeDto>> GetByIdAsync(string code, CancellationToken cancellationToken = default)
    {
        var access = await BackendRules.ValidateActorAsync(db, currentUser.GetCurrentUser(), cancellationToken);
        if (!access.Succeeded) return Failure<StocktakeDto>(access);
        var receipt = await Query().SingleOrDefaultAsync(x => x.SoPhieuKK == code.Trim(), cancellationToken);
        return receipt is null ? ServiceResult<StocktakeDto>.NotFound("Không tìm thấy phiếu kiểm kê.") : ServiceResult<StocktakeDto>.Ok(Map(receipt));
    }

    public async Task<ServiceResult<StocktakeDto>> CreateAsync(CreateStocktakeRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            return await CreateCoreAsync(request, cancellationToken);
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<StocktakeDto>.Conflict("Dữ liệu đang được cập nhật; hãy kiểm tra lại và gửi lại cùng mã phiếu kiểm kê.");
        }
    }

    private async Task<ServiceResult<StocktakeDto>> CreateCoreAsync(CreateStocktakeRequest request, CancellationToken cancellationToken)
    {
        var code = (request.VoucherCode ?? string.Empty).Trim();
        if (!ValidationHelpers.IsVoucherCodeValid(code, "KK"))
            return ServiceResult<StocktakeDto>.Validation("Mã phiếu kiểm kê không hợp lệ; lấy mã mới một lần và giữ nguyên khi gửi lại yêu cầu.");
        var now = BackendRules.VietnamNow(clock);
        var today = DateOnly.FromDateTime(now);
        if (request.StocktakeDate is { } requestedDate && requestedDate != today)
            return ServiceResult<StocktakeDto>.Validation("Chỉ kiểm kê tại thời điểm hiện tại, không lập hồi tố hoặc ngày tương lai.");
        var note = NormalizeOptionalText(request.Note);
        if (note?.Length > 255)
            return ServiceResult<StocktakeDto>.Validation("Ghi chú không quá 255 ký tự.");
        if (request.Lines is null || request.Lines.Count == 0)
            return ServiceResult<StocktakeDto>.Validation("Phiếu kiểm kê phải có ít nhất một sản phẩm.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var access = await CheckWriterAsync(cancellationToken);
        if (!access.Succeeded) return Failure<StocktakeDto>(access);
        if (await LockAsync(code, cancellationToken) is not null)
            return ServiceResult<StocktakeDto>.Conflict("Mã phiếu kiểm kê đã được ghi nhận; không tạo lại cùng yêu cầu.");
        if (await periodLock.IsDateLockedAsync(today, cancellationToken))
            return ServiceResult<StocktakeDto>.Conflict("Kỳ kế toán đã chốt hoặc khóa; không thể lập phiếu kiểm kê.");

        var validation = await BuildLinesAsync(code, request.Lines, null, cancellationToken);
        if (!validation.Succeeded) return Failure<StocktakeDto>(validation);
        db.PhieuKiemKes.Add(new PhieuKiemKe
        {
            SoPhieuKK = code, NgayKiemKe = now, MaNV_KiemKe = currentUser.GetCurrentUser().UserId,
            TrangThaiXacNhan = Pending, GhiChu = note, ChiTiets = validation.Data!
        });
        await db.SaveChangesAsync(cancellationToken);
        var saved = await Query().SingleAsync(x => x.SoPhieuKK == code, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<StocktakeDto>.Ok(Map(saved), "Đã lưu phiếu kiểm kê chờ xác nhận; tồn kho hệ thống được giữ nguyên.");
    }

    public async Task<ServiceResult<StocktakeDto>> UpdateAsync(string code, UpdateStocktakeRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            return await UpdateCoreAsync(code, request, cancellationToken);
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<StocktakeDto>.Conflict("Dữ liệu đang được cập nhật; hãy tải lại phiếu kiểm kê và thử lại.");
        }
    }

    private async Task<ServiceResult<StocktakeDto>> UpdateCoreAsync(string code, UpdateStocktakeRequest request, CancellationToken cancellationToken)
    {
        code = (code ?? string.Empty).Trim();
        var note = NormalizeOptionalText(request.Note);
        if (note?.Length > 255)
            return ServiceResult<StocktakeDto>.Validation("Ghi chú không quá 255 ký tự.");
        if (request.Lines is null || request.Lines.Count == 0)
            return ServiceResult<StocktakeDto>.Validation("Phiếu kiểm kê phải có ít nhất một sản phẩm.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var access = await CheckWriterAsync(cancellationToken);
        if (!access.Succeeded) return Failure<StocktakeDto>(access);
        var receipt = await LockAsync(code, cancellationToken);
        if (receipt is null) return ServiceResult<StocktakeDto>.NotFound("Không tìm thấy phiếu kiểm kê.");
        code = receipt.SoPhieuKK;
        if (!string.Equals(receipt.MaNV_KiemKe, currentUser.GetCurrentUser().UserId, StringComparison.OrdinalIgnoreCase))
            return ServiceResult<StocktakeDto>.Forbidden("Chỉ người lập được sửa phiếu kiểm kê của mình.");
        if (receipt.TrangThaiXacNhan != Pending)
            return ServiceResult<StocktakeDto>.Conflict("Chỉ được sửa phiếu kiểm kê đang Chờ xác nhận; phiếu đã xử lý được giữ nguyên.");
        if (await IsAnyPeriodLockedAsync(receipt.NgayKiemKe, BackendRules.VietnamNow(clock), cancellationToken))
            return ServiceResult<StocktakeDto>.Conflict("Kỳ của phiếu hoặc kỳ hiện tại đã chốt/khóa; không thể sửa phiếu kiểm kê.");

        // Sửa là chữa số nhập sai của lần đếm đó, nên giữ ngày kiểm kê và tồn hệ thống đã ghi khi lập.
        var snapshots = await db.CtPhieuKiemKes.AsNoTracking().Where(x => x.SoPhieuKK == code)
            .ToDictionaryAsync(x => x.MaSP, x => x.TonHeThong, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var validation = await BuildLinesAsync(code, request.Lines, snapshots, cancellationToken);
        if (!validation.Succeeded) return Failure<StocktakeDto>(validation);
        await db.PhieuKiemKes.Where(x => x.SoPhieuKK == code)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.GhiChu, note), cancellationToken);
        await db.CtPhieuKiemKes.Where(x => x.SoPhieuKK == code).ExecuteDeleteAsync(cancellationToken);
        db.CtPhieuKiemKes.AddRange(validation.Data!);
        await db.SaveChangesAsync(cancellationToken);
        var saved = await Query().SingleAsync(x => x.SoPhieuKK == code, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<StocktakeDto>.Ok(Map(saved), "Đã cập nhật phiếu kiểm kê chờ xác nhận.");
    }

    /// <param name="snapshots">Tồn hệ thống đã ghi trên phiếu đang sửa; null khi lập phiếu mới.</param>
    private async Task<ServiceResult<List<CtPhieuKiemKe>>> BuildLinesAsync(string code, List<StocktakeLineRequest> requested,
        Dictionary<string, decimal>? snapshots, CancellationToken cancellationToken)
    {
        var normalizedLines = new List<(string ProductId, decimal ActualQuantity, string? Reason)>(requested.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in requested)
        {
            if (item is null) return ServiceResult<List<CtPhieuKiemKe>>.Validation("Dòng kiểm kê không hợp lệ.");
            var productId = (item.ProductId ?? string.Empty).Trim();
            if (productId.Length == 0 || productId.Length > 20 || !seen.Add(productId))
                return ServiceResult<List<CtPhieuKiemKe>>.Validation("Mã sản phẩm không hợp lệ hoặc bị lặp trong phiếu kiểm kê.");
            normalizedLines.Add((productId, item.ActualQuantity, NormalizeOptionalText(item.Reason)));
        }

        // Khóa các dòng SANPHAM theo thứ tự MaSP tăng dần giống SaleService và PurchaseService để tránh deadlock AB-BA.
        var products = new Dictionary<string, SanPham>(StringComparer.OrdinalIgnoreCase);
        foreach (var productId in seen.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var productQuery = db.Database.IsSqlServer()
                ? db.SanPhams.FromSqlInterpolated($"SELECT * FROM [SANPHAM] WITH (UPDLOCK, HOLDLOCK) WHERE [MaSP] = {productId}")
                : db.SanPhams.Where(x => x.MaSP == productId);
            var product = await productQuery.AsNoTracking().Include(x => x.LoaiSanPham).ThenInclude(x => x.DonViTinh)
                .SingleOrDefaultAsync(cancellationToken);
            if (product is null) return ServiceResult<List<CtPhieuKiemKe>>.Validation($"Không tìm thấy sản phẩm {productId}.");
            products[productId] = product;
        }

        // Kiểm kê toàn kho: phiếu mới phải có mọi sản phẩm còn tồn, kể cả hàng ngừng kinh doanh;
        // phiếu đang sửa giữ đủ những sản phẩm còn tồn tại thời điểm lập.
        var required = snapshots is null
            ? await db.SanPhams.AsNoTracking().Where(x => x.SoLuongTon > 0m).Select(x => x.MaSP).ToListAsync(cancellationToken)
            : snapshots.Where(x => x.Value > 0m).Select(x => x.Key).ToList();
        var missing = required.Where(x => !seen.Contains(x)).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
        if (missing.Count > 0)
            return ServiceResult<List<CtPhieuKiemKe>>.Validation("Phiếu kiểm kê phải có đủ sản phẩm còn tồn; còn thiếu: "
                + string.Join(", ", missing.Take(10)) + (missing.Count > 10 ? $" và {missing.Count - 10} sản phẩm khác." : "."));

        var lines = new List<CtPhieuKiemKe>(normalizedLines.Count);
        foreach (var item in normalizedLines)
        {
            var product = products[item.ProductId];
            var systemQuantity = snapshots is not null && snapshots.TryGetValue(product.MaSP, out var recorded)
                ? recorded : product.SoLuongTon;
            // Số 0 hợp lệ cho kiểm kê; số dương áp dụng cùng quy tắc đơn vị như mua/bán.
            if (item.ActualQuantity < 0m || item.ActualQuantity > MaxQuantity ||
                (item.ActualQuantity > 0m && !ValidationHelpers.IsQuantityValidForUnit(item.ActualQuantity, product.LoaiSanPham.DonViTinh.ChoPhepSoLe)))
                return ServiceResult<List<CtPhieuKiemKe>>.Validation($"Tồn thực tế của {item.ProductId} phải không âm, đúng đơn vị và tối đa ba chữ số thập phân.");
            if (item.Reason?.Length > 255 || (item.ActualQuantity != systemQuantity && item.Reason is null))
                return ServiceResult<List<CtPhieuKiemKe>>.Validation($"Chênh lệch của {item.ProductId} phải có lý do, tối đa 255 ký tự.");
            lines.Add(new CtPhieuKiemKe
            {
                SoPhieuKK = code, MaSP = product.MaSP, TonHeThong = systemQuantity,
                TonThucTe = item.ActualQuantity, LyDoChenhLech = item.Reason
            });
        }
        return ServiceResult<List<CtPhieuKiemKe>>.Ok(lines);
    }

    public Task<ServiceResult<StocktakeDto>> ConfirmAsync(string code, CancellationToken cancellationToken = default) =>
        ProcessAsync(code, true, null, cancellationToken);

    public Task<ServiceResult<StocktakeDto>> RejectAsync(string code, RejectStocktakeRequest request, CancellationToken cancellationToken = default) =>
        ProcessAsync(code, false, request.Reason, cancellationToken);

    private async Task<ServiceResult<StocktakeDto>> ProcessAsync(string code, bool confirm, string? reason, CancellationToken cancellationToken)
    {
        try
        {
            return await ProcessCoreAsync(code, confirm, reason, cancellationToken);
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<StocktakeDto>.Conflict("Dữ liệu đang được cập nhật; hãy tải lại phiếu kiểm kê và thử lại.");
        }
    }

    private async Task<ServiceResult<StocktakeDto>> ProcessCoreAsync(string code, bool confirm, string? reason, CancellationToken cancellationToken)
    {
        code = (code ?? string.Empty).Trim();
        reason = confirm ? null : NormalizeOptionalText(reason);
        if (!confirm && (reason is null || reason.Length > 255))
            return ServiceResult<StocktakeDto>.Validation("Lý do từ chối là bắt buộc và không quá 255 ký tự.");
        var action = confirm ? "xác nhận" : "từ chối";

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
        if (!access.Succeeded) return Failure<StocktakeDto>(access);
        if (!actor.EffectiveCanApproveVouchers)
            return ServiceResult<StocktakeDto>.Forbidden($"Chỉ quản lý có quyền {action} phiếu kiểm kê.");
        var receipt = await LockAsync(code, cancellationToken);
        if (receipt is null) return ServiceResult<StocktakeDto>.NotFound("Không tìm thấy phiếu kiểm kê.");
        if (receipt.TrangThaiXacNhan != Pending)
            return ServiceResult<StocktakeDto>.Conflict("Phiếu kiểm kê đã được xác nhận hoặc từ chối; không được xử lý lại hoặc sửa kết quả.");
        if (string.Equals(receipt.MaNV_KiemKe, actor.UserId, StringComparison.OrdinalIgnoreCase))
            return ServiceResult<StocktakeDto>.Forbidden($"Người {action} phải khác người thực hiện kiểm kê.");
        var now = BackendRules.VietnamNow(clock);
        if (now < receipt.NgayKiemKe)
            return ServiceResult<StocktakeDto>.Validation($"Thời điểm {action} không được trước thời điểm kiểm kê.");
        if (await IsAnyPeriodLockedAsync(receipt.NgayKiemKe, now, cancellationToken))
            return ServiceResult<StocktakeDto>.Conflict($"Kỳ của phiếu hoặc kỳ hiện tại đã chốt/khóa; không thể {action} kiểm kê.");
        if (confirm && !await db.CtPhieuKiemKes.AnyAsync(x => x.SoPhieuKK == code, cancellationToken))
            return ServiceResult<StocktakeDto>.Validation("Không thể xác nhận phiếu kiểm kê không có dòng sản phẩm.");

        var status = confirm ? Confirmed : Rejected;
        var affected = await db.PhieuKiemKes.Where(x => x.SoPhieuKK == code && x.TrangThaiXacNhan == Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThaiXacNhan, status)
                .SetProperty(x => x.MaNV_XacNhan, actor.UserId).SetProperty(x => x.NgayXacNhan, (DateTime?)now)
                .SetProperty(x => x.LyDoTuChoi, reason), cancellationToken);
        if (affected != 1) return ServiceResult<StocktakeDto>.Conflict("Phiếu kiểm kê đã thay đổi; hãy tải lại.");
        var saved = await Query().SingleAsync(x => x.SoPhieuKK == code, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<StocktakeDto>.Ok(Map(saved), confirm
            ? "Đã xác nhận kiểm kê; không điều chỉnh tồn kho."
            : "Đã từ chối phiếu kiểm kê; tồn kho không thay đổi.");
    }

    public async Task<ServiceResult<IReadOnlyDictionary<string, PreviousDifferenceDto>>> GetPreviousDifferencesAsync(
        DateTime? before = null, CancellationToken cancellationToken = default)
    {
        var access = await BackendRules.ValidateActorAsync(db, currentUser.GetCurrentUser(), cancellationToken);
        if (!access.Succeeded) return Failure<IReadOnlyDictionary<string, PreviousDifferenceDto>>(access);
        var lines = db.CtPhieuKiemKes.AsNoTracking().Where(x => x.PhieuKiemKe.TrangThaiXacNhan == Confirmed);
        if (before is { } limit) lines = lines.Where(x => x.PhieuKiemKe.NgayKiemKe < limit);
        var latest = await lines.GroupBy(x => x.MaSP)
            .Select(g => g.OrderByDescending(x => x.PhieuKiemKe.NgayKiemKe).ThenByDescending(x => x.MaCTKK)
                .Select(x => new PreviousDifferenceDto(x.MaSP, x.SoPhieuKK, x.PhieuKiemKe.NgayKiemKe, x.ChenhLech, x.LyDoChenhLech))
                .First())
            .ToListAsync(cancellationToken);
        return ServiceResult<IReadOnlyDictionary<string, PreviousDifferenceDto>>.Ok(latest.Where(x => x.Difference != 0m)
            .ToDictionary(x => x.ProductId, StringComparer.OrdinalIgnoreCase));
    }

    private async Task<bool> IsAnyPeriodLockedAsync(DateTime stocktakeAt, DateTime now, CancellationToken cancellationToken) =>
        await periodLock.IsDateLockedAsync(DateOnly.FromDateTime(stocktakeAt), cancellationToken) ||
        await periodLock.IsDateLockedAsync(DateOnly.FromDateTime(now), cancellationToken);

    private async Task<ServiceResult> CheckWriterAsync(CancellationToken cancellationToken)
    {
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
        if (!access.Succeeded) return access;
        return actor.EffectiveCanCreateStocktake ? ServiceResult.Ok() : ServiceResult.Forbidden("Bạn không có quyền lập phiếu kiểm kê.");
    }

    private Task<PhieuKiemKe?> LockAsync(string code, CancellationToken cancellationToken) =>
        (db.Database.IsSqlServer()
            ? db.PhieuKiemKes.FromSqlInterpolated($"SELECT * FROM [PHIEUKIEMKE] WITH (UPDLOCK, HOLDLOCK) WHERE [SoPhieuKK] = {code}")
            : db.PhieuKiemKes.Where(x => x.SoPhieuKK == code))
        .AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    private IQueryable<PhieuKiemKe> Query() => db.PhieuKiemKes.AsNoTracking()
        .Include(x => x.NguoiKiemKe)
        .Include(x => x.NguoiXacNhan)
        .Include(x => x.ChiTiets).ThenInclude(x => x.SanPham).ThenInclude(x => x.LoaiSanPham).ThenInclude(x => x.DonViTinh);

    private static string? NormalizeOptionalText(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    private static StocktakeDto Map(PhieuKiemKe receipt) => new(receipt.SoPhieuKK, receipt.NgayKiemKe,
        receipt.MaNV_KiemKe, receipt.NguoiKiemKe.TenNV, receipt.TrangThaiXacNhan, receipt.MaNV_XacNhan,
        receipt.NgayXacNhan, receipt.GhiChu, receipt.ChiTiets.OrderBy(x => x.MaCTKK).Select(x => new StocktakeLineDto(
            x.MaCTKK, x.MaSP, x.SanPham.TenSP, x.SanPham.LoaiSanPham.DonViTinh.TenDVT,
            x.SanPham.LoaiSanPham.DonViTinh.ChoPhepSoLe, x.TonHeThong, x.TonThucTe, x.ChenhLech, x.LyDoChenhLech)).ToList())
    {
        ConfirmedByName = receipt.NguoiXacNhan?.TenNV,
        RejectionReason = receipt.LyDoTuChoi
    };

    private static ServiceResult<T> Failure<T>(ServiceResult result) => ServiceResult<T>.Fail(result.ErrorCode, result.Errors.ToArray());
}
