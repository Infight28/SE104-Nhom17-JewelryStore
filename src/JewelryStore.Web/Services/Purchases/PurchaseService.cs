using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Purchases;

public interface IPurchaseService
{
    Task<ServiceResult<IReadOnlyList<PurchaseReceiptDto>>> SearchAsync(PurchaseFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> GetByIdAsync(string code, CancellationToken cancellationToken = default);
    Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> CreateAsync(CreatePurchaseReceiptRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> UpdateAsync(string code, UpdatePurchaseReceiptRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> ApproveAsync(string code, CancellationToken cancellationToken = default);
    Task<ServiceResult<PurchaseReceiptDto>> RejectAsync(string code, RejectPurchaseRequest request, CancellationToken cancellationToken = default);
}

public sealed class PurchaseService : IPurchaseService
{
    private const string Pending = "Chờ duyệt";
    private const string Approved = "Đã duyệt";
    private const string Rejected = "Từ chối";
    private const decimal MaxQuantity = 999999999999999.999m;
    private const decimal MaxMoney = 99999999999999999.99m;

    private readonly ApplicationDbContext _db;
    private readonly IPeriodLockChecker _periodLock;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public PurchaseService(ApplicationDbContext db, IPeriodLockChecker periodLock, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _periodLock = periodLock;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ServiceResult<IReadOnlyList<PurchaseReceiptDto>>> SearchAsync(
        PurchaseFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var actorCheck = await BackendRules.ValidateActorAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!actorCheck.Succeeded)
            return Failure<IReadOnlyList<PurchaseReceiptDto>>(actorCheck);

        if (filter?.FromDate is not null && filter.ToDate is not null && filter.FromDate > filter.ToDate)
            return ServiceResult<IReadOnlyList<PurchaseReceiptDto>>.Validation("Từ ngày không được lớn hơn Đến ngày.");
        if (filter?.MinTotal < 0m)
            return ServiceResult<IReadOnlyList<PurchaseReceiptDto>>.Validation("Tổng tiền tối thiểu không được âm.");

        var query = ReceiptQuery();
        if (filter?.FromDate is { } from)
            query = query.Where(r => r.NgayLap >= from.ToDateTime(TimeOnly.MinValue));
        if (filter?.ToDate is { } to)
        {
            if (to == DateOnly.MaxValue)
                return ServiceResult<IReadOnlyList<PurchaseReceiptDto>>.Validation("Đến ngày không hợp lệ.");
            var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(r => r.NgayLap < end);
        }
        if (!string.IsNullOrWhiteSpace(filter?.Status))
        {
            var status = filter.Status.Trim();
            if (status is not (Pending or Approved or Rejected))
                return ServiceResult<IReadOnlyList<PurchaseReceiptDto>>.Validation("Trạng thái phiếu mua không hợp lệ.");
            query = query.Where(r => r.TrangThaiXuLy == status);
        }
        if (!string.IsNullOrWhiteSpace(filter?.SupplierId))
        {
            var supplierId = filter.SupplierId.Trim();
            query = query.Where(r => r.MaNCC == supplierId);
        }
        if (!string.IsNullOrWhiteSpace(filter?.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            var digits = ValidationHelpers.PhoneSearchDigits(keyword);
            query = query.Where(r => r.SoPhieuMua.Contains(keyword)
                || r.MaNCC.Contains(keyword)
                || r.NhaCungCap.TenNCC.Contains(keyword)
                || (r.NhaCungCap.SoDienThoai != null && (r.NhaCungCap.SoDienThoai.Contains(keyword)
                    || (digits != "" && r.NhaCungCap.SoDienThoai.Contains(digits))))
                || r.NguoiLap.TenNV.Contains(keyword));
        }

        var receipts = await query.OrderByDescending(r => r.NgayLap).ThenByDescending(r => r.SoPhieuMua)
            .ToListAsync(cancellationToken);
        var result = receipts.Select(MapToDto);
        if (filter?.MinTotal is { } minimum)
            result = result.Where(r => r.TotalAmount >= minimum);
        return ServiceResult<IReadOnlyList<PurchaseReceiptDto>>.Ok(result.ToList());
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> GetByIdAsync(string code, CancellationToken cancellationToken = default)
    {
        var actorCheck = await BackendRules.ValidateActorAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!actorCheck.Succeeded)
            return Failure<PurchaseReceiptDto>(actorCheck);
        var receipt = await LoadReceiptAsync(code.Trim(), cancellationToken);
        return receipt is null
            ? ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.")
            : ServiceResult<PurchaseReceiptDto>.Ok(MapToDto(receipt));
    }

    public async Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken cancellationToken = default)
    {
        var actorCheck = await ValidateWriterAsync(_currentUser.GetCurrentUser(), cancellationToken);
        return actorCheck.Succeeded
            ? ServiceResult<string>.Ok(ValidationHelpers.CreateVoucherCode("PM"))
            : Failure<string>(actorCheck);
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> CreateAsync(
        CreatePurchaseReceiptRequest request, CancellationToken cancellationToken = default)
    {
        var code = (request.VoucherCode ?? string.Empty).Trim();
        if (!ValidationHelpers.IsVoucherCodeValid(code, "PM"))
            return ServiceResult<PurchaseReceiptDto>.Validation("Mã phiếu mua không hợp lệ; lấy mã từ chức năng tạo phiếu mới và dùng lại mã đó khi gửi lại yêu cầu.");

        var now = BackendRules.VietnamNow(_clock);
        var today = DateOnly.FromDateTime(now);
        if (request.ReceiptDate.HasValue && request.ReceiptDate.Value != today)
            return ServiceResult<PurchaseReceiptDto>.Validation("Phiếu mua phải được lập trong ngày hiện tại, không lập hồi tố hoặc ngày tương lai.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        // Lock the voucher key/range first. Reusing a request code never creates another receipt.
        if (await LockReceiptAsync(code, cancellationToken) is not null)
            return ServiceResult<PurchaseReceiptDto>.Conflict("Mã phiếu này đã được ghi nhận. Hãy mở lại phiếu, không tạo phiếu khác khi gửi lại cùng yêu cầu.");

        var actor = _currentUser.GetCurrentUser();
        var actorCheck = await ValidateWriterAsync(actor, cancellationToken);
        if (!actorCheck.Succeeded)
            return Failure<PurchaseReceiptDto>(actorCheck);
        if (await _periodLock.IsDateLockedAsync(today, cancellationToken))
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán đã chốt hoặc khóa; không thể lập phiếu mua.");

        var validation = await ValidateLinesAsync(request.SupplierId, request.Lines, false, cancellationToken);
        if (!validation.Succeeded)
            return Failure<PurchaseReceiptDto>(validation);

        var receipt = new PhieuMuaHang
        {
            SoPhieuMua = code,
            NgayLap = now,
            MaNCC = validation.Data!.SupplierId,
            MaNV_Lap = actor.UserId,
            TrangThaiXuLy = Pending,
            ChiTiets = BuildLines(code, validation.Data.Lines)
        };
        _db.PhieuMuaHangs.Add(receipt);
        await _db.SaveChangesAsync(cancellationToken);
        var result = MapToDto((await LoadReceiptAsync(code, cancellationToken))!);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<PurchaseReceiptDto>.Ok(result, "Đã lưu phiếu mua chờ duyệt; chưa thay đổi tồn kho hoặc giá mua.");
    }

    public async Task<ServiceResult<PurchaseReceiptDto>> UpdateAsync(
        string code, UpdatePurchaseReceiptRequest request, CancellationToken cancellationToken = default)
    {
        code = code.Trim();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var receipt = await LockReceiptAsync(code, cancellationToken);
        if (receipt is null)
            return ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.");

        var actor = _currentUser.GetCurrentUser();
        var actorCheck = await ValidateWriterAsync(actor, cancellationToken);
        if (!actorCheck.Succeeded)
            return Failure<PurchaseReceiptDto>(actorCheck);
        if (!string.Equals(receipt.MaNV_Lap, actor.UserId, StringComparison.OrdinalIgnoreCase))
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Chỉ người lập được sửa phiếu mua của mình.");
        if (receipt.TrangThaiXuLy != Pending)
            return ServiceResult<PurchaseReceiptDto>.Conflict("Chỉ được sửa phiếu mua đang Chờ duyệt; phiếu đã xử lý được giữ nguyên.");
        if (await IsPeriodClosedAsync(receipt.NgayLap, BackendRules.VietnamNow(_clock), cancellationToken))
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán của phiếu hoặc kỳ hiện tại đã chốt/khóa; không thể sửa.");

        var validation = await ValidateLinesAsync(request.SupplierId, request.Lines, false, cancellationToken);
        if (!validation.Succeeded)
            return Failure<PurchaseReceiptDto>(validation);

        var supplierId = validation.Data!.SupplierId;
        var updated = await _db.PhieuMuaHangs
            .Where(r => r.SoPhieuMua == code && r.TrangThaiXuLy == Pending && r.MaNV_Lap == actor.UserId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.MaNCC, supplierId), cancellationToken);
        if (updated != 1)
            return ServiceResult<PurchaseReceiptDto>.Conflict("Phiếu đã thay đổi; hãy tải lại trước khi sửa.");

        // Keep NgayLap unchanged and replace pending details inside the same transaction.
        await _db.CtPhieuMuaHangs.Where(l => l.SoPhieuMua == code).ExecuteDeleteAsync(cancellationToken);
        _db.CtPhieuMuaHangs.AddRange(BuildLines(code, validation.Data.Lines));
        await _db.SaveChangesAsync(cancellationToken);
        var result = MapToDto((await LoadReceiptAsync(code, cancellationToken))!);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<PurchaseReceiptDto>.Ok(result, "Đã cập nhật phiếu mua chờ duyệt.");
    }

    public Task<ServiceResult<PurchaseReceiptDto>> ApproveAsync(string code, CancellationToken cancellationToken = default) =>
        ProcessAsync(code, true, null, cancellationToken);

    public Task<ServiceResult<PurchaseReceiptDto>> RejectAsync(
        string code, RejectPurchaseRequest request, CancellationToken cancellationToken = default) =>
        ProcessAsync(code, false, request.Reason, cancellationToken);

    private async Task<ServiceResult<PurchaseReceiptDto>> ProcessAsync(
        string code, bool approve, string? reason, CancellationToken cancellationToken)
    {
        code = code.Trim();
        reason = approve ? null : reason?.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
        if (!approve && (string.IsNullOrWhiteSpace(reason) || reason.Length > 255))
            return ServiceResult<PurchaseReceiptDto>.Validation("Lý do từ chối là bắt buộc và không quá 255 ký tự.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var receipt = await LockReceiptAsync(code, cancellationToken);
        if (receipt is null)
            return ServiceResult<PurchaseReceiptDto>.NotFound("Không tìm thấy phiếu mua hàng.");

        var actor = _currentUser.GetCurrentUser();
        var actorCheck = await BackendRules.ValidateActorAsync(_db, actor, cancellationToken);
        if (!actorCheck.Succeeded)
            return Failure<PurchaseReceiptDto>(actorCheck);
        if (actor.Role != UserRole.Manager || !actor.EffectiveCanApproveVouchers)
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Chỉ Quản lý đang làm việc được duyệt hoặc từ chối phiếu mua.");
        if (string.Equals(receipt.MaNV_Lap, actor.UserId, StringComparison.OrdinalIgnoreCase))
            return ServiceResult<PurchaseReceiptDto>.Forbidden("Người xử lý phải khác người lập phiếu.");
        if (receipt.TrangThaiXuLy != Pending)
            return ServiceResult<PurchaseReceiptDto>.Conflict("Phiếu đã được xử lý; không được duyệt hoặc từ chối lại.");

        var now = BackendRules.VietnamNow(_clock);
        if (now < receipt.NgayLap)
            return ServiceResult<PurchaseReceiptDto>.Validation("Thời điểm xử lý không được trước ngày lập phiếu.");
        if (await IsPeriodClosedAsync(receipt.NgayLap, now, cancellationToken))
            return ServiceResult<PurchaseReceiptDto>.Conflict("Kỳ kế toán của phiếu hoặc kỳ xử lý đã chốt/khóa; không thể xử lý.");

        ValidatedPurchase? validated = null;
        if (approve)
        {
            var lines = await _db.CtPhieuMuaHangs.AsNoTracking().Where(l => l.SoPhieuMua == code)
                .OrderBy(l => l.SoDong).Select(l => new PurchaseReceiptLineRequest
                {
                    ProductId = l.MaSP,
                    Quantity = l.SoLuong,
                    UnitPrice = l.DonGiaMua
                }).ToListAsync(cancellationToken);
            var validation = await ValidateLinesAsync(receipt.MaNCC, lines, true, cancellationToken);
            if (!validation.Succeeded)
                return Failure<PurchaseReceiptDto>(validation);
            validated = validation.Data!;
        }

        var status = approve ? Approved : Rejected;
        var changed = await _db.PhieuMuaHangs.Where(r => r.SoPhieuMua == code && r.TrangThaiXuLy == Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.TrangThaiXuLy, status)
                .SetProperty(r => r.MaNV_XuLy, actor.UserId)
                .SetProperty(r => r.NgayXuLy, (DateTime?)now)
                .SetProperty(r => r.LyDoXuLy, reason), cancellationToken);
        if (changed != 1)
            return ServiceResult<PurchaseReceiptDto>.Conflict("Phiếu đã được xử lý bởi yêu cầu khác; hãy tải lại.");

        if (approve)
        {
            foreach (var line in validated!.Lines.OrderBy(l => l.ProductId, StringComparer.Ordinal))
            {
                var quantity = line.Quantity;
                var price = line.UnitPrice;
                var updated = await _db.SanPhams
                    .Where(p => p.MaSP == line.ProductId && p.TinhTrang == "Đang kinh doanh"
                        && p.SoLuongTon <= MaxQuantity - quantity)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(p => p.SoLuongTon, p => p.SoLuongTon + quantity)
                        .SetProperty(p => p.DonGiaMua, price), cancellationToken);
                if (updated != 1)
                    return ServiceResult<PurchaseReceiptDto>.Conflict("Sản phẩm đã thay đổi hoặc tồn kho vượt giới hạn; phiếu chưa được ghi nhận.");
            }
        }

        var result = MapToDto((await LoadReceiptAsync(code, cancellationToken))!);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<PurchaseReceiptDto>.Ok(result, approve
            ? "Đã duyệt phiếu mua, tăng tồn và cập nhật giá mua đúng một lần."
            : "Đã từ chối phiếu mua; tồn kho và giá mua không thay đổi.");
    }

    private async Task<ServiceResult> ValidateWriterAsync(ActorContext actor, CancellationToken cancellationToken)
    {
        var result = await BackendRules.ValidateActorAsync(_db, actor, cancellationToken);
        if (!result.Succeeded)
            return result;
        return actor.Role == UserRole.WarehouseStaff && actor.EffectiveCanCreatePurchase
            ? ServiceResult.Ok()
            : ServiceResult.Forbidden("Chỉ Nhân viên kho đang làm việc được lập hoặc sửa phiếu mua.");
    }

    private async Task<bool> IsPeriodClosedAsync(DateTime receiptDate, DateTime processingDate, CancellationToken cancellationToken)
    {
        if (await _periodLock.IsDateLockedAsync(DateOnly.FromDateTime(receiptDate), cancellationToken))
            return true;
        return (receiptDate.Year != processingDate.Year || receiptDate.Month != processingDate.Month)
            && await _periodLock.IsDateLockedAsync(DateOnly.FromDateTime(processingDate), cancellationToken);
    }

    private async Task<ServiceResult<ValidatedPurchase>> ValidateLinesAsync(
        string? supplierId, IReadOnlyList<PurchaseReceiptLineRequest>? requests,
        bool lockProducts, CancellationToken cancellationToken)
    {
        supplierId = supplierId?.Trim();
        if (string.IsNullOrWhiteSpace(supplierId) || supplierId.Length > 20)
            return ServiceResult<ValidatedPurchase>.Validation("Nhà cung cấp là bắt buộc.");
        if (requests is null || requests.Count == 0)
            return ServiceResult<ValidatedPurchase>.Validation("Phiếu mua phải có ít nhất một dòng sản phẩm.");
        if (requests.Any(l => l is null || string.IsNullOrWhiteSpace(l.ProductId) || l.ProductId.Trim().Length > 20))
            return ServiceResult<ValidatedPurchase>.Validation("Mỗi dòng phải có mã sản phẩm hợp lệ.");

        var codes = requests.Select(l => l.ProductId.Trim()).ToList();
        if (codes.Distinct(StringComparer.OrdinalIgnoreCase).Count() != codes.Count)
            return ServiceResult<ValidatedPurchase>.Validation("Mỗi sản phẩm chỉ xuất hiện một lần trên phiếu mua.");

        var products = new Dictionary<string, SanPham>(StringComparer.OrdinalIgnoreCase);
        // Lock every stock row in the same order as the sale workflow, before reading its current stock.
        foreach (var code in codes.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var query = lockProducts && _db.Database.IsSqlServer()
                ? _db.SanPhams.FromSqlInterpolated($"SELECT * FROM [SANPHAM] WITH (UPDLOCK, HOLDLOCK) WHERE [MaSP] = {code}")
                : _db.SanPhams.Where(p => p.MaSP == code);
            var product = await query.AsNoTracking().Include(p => p.LoaiSanPham).ThenInclude(t => t.DonViTinh)
                .SingleOrDefaultAsync(cancellationToken);
            if (product is null || product.TinhTrang != "Đang kinh doanh")
                return ServiceResult<ValidatedPurchase>.Validation($"Sản phẩm '{code}' không tồn tại hoặc đã ngừng kinh doanh.");
            products[code] = product;
        }

        var supplier = await _db.NhaCungCaps.AsNoTracking()
            .SingleOrDefaultAsync(s => s.MaNCC == supplierId && s.TinhTrang == "Đang hợp tác", cancellationToken);
        if (supplier is null)
            return ServiceResult<ValidatedPurchase>.Validation("Nhà cung cấp không tồn tại hoặc đã ngừng hợp tác.");

        var lines = new List<ValidatedLine>();
        decimal total = 0m;
        for (var index = 0; index < requests.Count; index++)
        {
            var request = requests[index];
            var product = products[codes[index]];
            if (product.LoaiSanPham?.DonViTinh is null)
                return ServiceResult<ValidatedPurchase>.Validation($"Sản phẩm '{product.MaSP}' thiếu loại sản phẩm hoặc đơn vị tính.");
            if (request.Quantity > MaxQuantity
                || !ValidationHelpers.IsQuantityValidForUnit(request.Quantity, product.LoaiSanPham.DonViTinh.ChoPhepSoLe))
                return ServiceResult<ValidatedPurchase>.Validation($"Dòng {index + 1}: số lượng phải dương, phù hợp đơn vị tính và có tối đa ba chữ số thập phân.");

            if (request.UnitPrice <= 0m || request.UnitPrice > MaxMoney
                || ValidationHelpers.RoundMoney(request.UnitPrice) != request.UnitPrice)
                return ServiceResult<ValidatedPurchase>.Validation($"Dòng {index + 1}: đơn giá mua phải lớn hơn 0, tối đa 2 chữ số thập phân và nằm trong giới hạn lưu trữ.");
            var price = ValidationHelpers.RoundMoney(request.UnitPrice);
            if (!ValidationHelpers.TryCalculateSellingPrice(price, product.LoaiSanPham.PhanTramLoiNhuan, out _))
                return ServiceResult<ValidatedPurchase>.Validation($"Dòng {index + 1}: đơn giá mua kết hợp tỷ lệ lợi nhuận làm giá bán vượt giới hạn lưu trữ.");
            if (lockProducts && product.SoLuongTon > MaxQuantity - request.Quantity)
                return ServiceResult<ValidatedPurchase>.Validation($"Dòng {index + 1}: tồn kho sau nhập vượt giới hạn lưu trữ.");
            try
            {
                var lineTotal = ValidationHelpers.RoundMoney(checked(request.Quantity * price));
                total = checked(total + lineTotal);
                if (total > MaxMoney)
                    return ServiceResult<ValidatedPurchase>.Validation("Tổng tiền phiếu vượt giới hạn tiền tệ.");
            }
            catch (OverflowException)
            {
                return ServiceResult<ValidatedPurchase>.Validation("Số lượng hoặc đơn giá làm tổng tiền vượt giới hạn tiền tệ.");
            }
            lines.Add(new ValidatedLine(product.MaSP, request.Quantity, price));
        }
        return ServiceResult<ValidatedPurchase>.Ok(new ValidatedPurchase(supplier.MaNCC, lines));
    }

    private async Task<PhieuMuaHang?> LockReceiptAsync(string code, CancellationToken cancellationToken)
    {
        var query = _db.Database.IsSqlServer()
            ? _db.PhieuMuaHangs.FromSqlInterpolated($"SELECT * FROM [PHIEUMUAHANG] WITH (UPDLOCK, HOLDLOCK) WHERE [SoPhieuMua] = {code}")
            : _db.PhieuMuaHangs.Where(r => r.SoPhieuMua == code);
        return await query.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
    }

    private IQueryable<PhieuMuaHang> ReceiptQuery() => _db.PhieuMuaHangs.AsNoTracking()
        .Include(r => r.NhaCungCap).Include(r => r.NguoiLap)
        .Include(r => r.ChiTiets).ThenInclude(l => l.SanPham)
            .ThenInclude(p => p.LoaiSanPham).ThenInclude(t => t.DonViTinh);

    private Task<PhieuMuaHang?> LoadReceiptAsync(string code, CancellationToken cancellationToken) =>
        ReceiptQuery().SingleOrDefaultAsync(r => r.SoPhieuMua == code, cancellationToken);

    private static List<CtPhieuMuaHang> BuildLines(string code, IReadOnlyList<ValidatedLine> lines) =>
        lines.Select((l, index) => new CtPhieuMuaHang
        {
            SoPhieuMua = code,
            SoDong = index + 1,
            MaSP = l.ProductId,
            SoLuong = l.Quantity,
            DonGiaMua = l.UnitPrice
        }).ToList();

    private static PurchaseReceiptDto MapToDto(PhieuMuaHang receipt)
    {
        var lines = receipt.ChiTiets.OrderBy(l => l.SoDong).Select(l => new PurchaseReceiptLineDto(
            l.SoDong, l.MaSP, l.SanPham.TenSP, l.SanPham.LoaiSanPham.DonViTinh.TenDVT,
            l.SanPham.LoaiSanPham.DonViTinh.ChoPhepSoLe, l.SoLuong, l.DonGiaMua,
            ValidationHelpers.RoundMoney(l.SoLuong * l.DonGiaMua))).ToList();
        return new PurchaseReceiptDto(receipt.SoPhieuMua, receipt.NgayLap, receipt.TrangThaiXuLy,
            receipt.MaNCC, receipt.NhaCungCap.TenNCC, receipt.NhaCungCap.SoDienThoai,
            receipt.MaNV_Lap, receipt.NguoiLap.TenNV, receipt.MaNV_XuLy, receipt.NgayXuLy,
            receipt.LyDoXuLy, lines.Sum(l => l.LineTotal), lines);
    }

    private static ServiceResult<T> Failure<T>(ServiceResult result) =>
        ServiceResult<T>.Fail(result.ErrorCode, result.Errors.ToArray());

    private sealed record ValidatedLine(string ProductId, decimal Quantity, decimal UnitPrice);
    private sealed record ValidatedPurchase(string SupplierId, IReadOnlyList<ValidatedLine> Lines);
}
