using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Sales;

public interface ISaleService
{
    Task<ServiceResult<IReadOnlyList<SaleReceiptDto>>> SearchAsync(SaleFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> GetByIdAsync(string voucherCode, CancellationToken cancellationToken = default);
    Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<SaleReceiptDto>> CreateAsync(CreateSaleReceiptRequest request, CancellationToken cancellationToken = default);
}

public sealed class SaleService : ISaleService
{
    private const decimal MaxMoney = 99_999_999_999_999_999.99m;
    private const decimal MaxQuantity = 999_999_999_999_999.999m;
    private readonly ApplicationDbContext _db;
    private readonly IPeriodLockChecker _periodLock;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public SaleService(ApplicationDbContext db, IPeriodLockChecker periodLock, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _periodLock = periodLock;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<ServiceResult<IReadOnlyList<SaleReceiptDto>>> SearchAsync(SaleFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var access = await BackendRules.ValidateActorAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!access.Succeeded)
            return ServiceResult<IReadOnlyList<SaleReceiptDto>>.Fail(access.ErrorCode, access.Errors.ToArray());
        if (filter?.FromDate > filter?.ToDate)
            return ServiceResult<IReadOnlyList<SaleReceiptDto>>.Validation("Từ ngày không được lớn hơn đến ngày.");
        if (filter?.MinTotal < 0)
            return ServiceResult<IReadOnlyList<SaleReceiptDto>>.Validation("Tổng tiền tối thiểu không được âm.");

        var query = ReceiptQuery();
        if (filter?.FromDate is { } fromDate)
            query = query.Where(x => x.NgayLap >= fromDate.ToDateTime(TimeOnly.MinValue));
        if (filter?.ToDate is { } toDate)
        {
            if (toDate == DateOnly.MaxValue)
                return ServiceResult<IReadOnlyList<SaleReceiptDto>>.Validation("Đến ngày không hợp lệ.");
            var end = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.NgayLap < end);
        }
        if (!string.IsNullOrWhiteSpace(filter?.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(x => x.SoPhieuBan.Contains(keyword) || (x.TenKhachHang != null && x.TenKhachHang.Contains(keyword)));
        }
        if (filter?.MinTotal is { } minTotal)
            query = query.Where(x => x.TongTien >= minTotal);

        var receipts = await query.OrderByDescending(x => x.NgayLap).ThenBy(x => x.SoPhieuBan).ToListAsync(cancellationToken);
        return ServiceResult<IReadOnlyList<SaleReceiptDto>>.Ok(receipts.Select(Map).ToList());
    }

    public async Task<ServiceResult<SaleReceiptDto>> GetByIdAsync(string voucherCode, CancellationToken cancellationToken = default)
    {
        var access = await BackendRules.ValidateActorAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!access.Succeeded)
            return ServiceResult<SaleReceiptDto>.Fail(access.ErrorCode, access.Errors.ToArray());
        var receipt = await ReceiptQuery().SingleOrDefaultAsync(x => x.SoPhieuBan == voucherCode, cancellationToken);
        return receipt is null
            ? ServiceResult<SaleReceiptDto>.NotFound("Không tìm thấy phiếu bán.")
            : ServiceResult<SaleReceiptDto>.Ok(Map(receipt));
    }

    public async Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(_db, actor, cancellationToken);
        if (!access.Succeeded)
            return ServiceResult<string>.Fail(access.ErrorCode, access.Errors.ToArray());
        return actor.EffectiveCanCreateSale
            ? ServiceResult<string>.Ok(ValidationHelpers.CreateVoucherCode("PB"))
            : ServiceResult<string>.Forbidden("Chỉ nhân viên bán hàng được lập phiếu bán.");
    }

    public async Task<ServiceResult<SaleReceiptDto>> CreateAsync(CreateSaleReceiptRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        var actorCheck = await BackendRules.ValidateActorAsync(_db, actor, cancellationToken);
        if (!actorCheck.Succeeded)
            return ServiceResult<SaleReceiptDto>.Fail(actorCheck.ErrorCode, actorCheck.Errors.ToArray());
        if (!actor.EffectiveCanCreateSale)
            return ServiceResult<SaleReceiptDto>.Forbidden("Chỉ nhân viên bán hàng được lập phiếu bán.");

        var code = (request.VoucherCode ?? string.Empty).Trim();
        if (!ValidationHelpers.IsVoucherCodeValid(code, "PB"))
            return ServiceResult<SaleReceiptDto>.Validation("Số phiếu không hợp lệ; tối đa 20 ký tự.");
        var now = BackendRules.VietnamNow(_clock);
        var today = DateOnly.FromDateTime(now);
        if (request.ReceiptDate.HasValue && request.ReceiptDate.Value != today)
            return ServiceResult<SaleReceiptDto>.Validation("Phiếu bán phải lập trong ngày hiện tại.");
        var customerName = request.CustomerName?.Trim();
        if (customerName?.Length > 100)
            return ServiceResult<SaleReceiptDto>.Validation("Tên khách hàng tối đa 100 ký tự.");
        if (request.PaymentMethod is not (PaymentMethod.Cash or PaymentMethod.BankTransfer))
            return ServiceResult<SaleReceiptDto>.Validation("Phương thức thanh toán không hợp lệ.");
        if (request.ReceivedAmount < 0 || request.ReceivedAmount > MaxMoney
            || ValidationHelpers.RoundMoney(request.ReceivedAmount) != request.ReceivedAmount)
            return ServiceResult<SaleReceiptDto>.Validation("Số tiền nhận phải không âm, tối đa 2 chữ số thập phân và nằm trong giới hạn lưu trữ.");
        if (request.Lines is null || request.Lines.Count == 0)
            return ServiceResult<SaleReceiptDto>.Validation("Phiếu bán phải có ít nhất một sản phẩm.");

        // Chỉ cộng số lượng cùng sản phẩm để kiểm tra và giảm tồn; giữ nguyên các dòng tính tiền.
        var quantities = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var line in request.Lines)
            {
                var productId = line?.ProductId?.Trim();
                if (line is null || string.IsNullOrWhiteSpace(productId) || productId.Length > 20 ||
                    line.Quantity <= 0 || line.Quantity > MaxQuantity || ValidationHelpers.RoundQuantity(line.Quantity) != line.Quantity)
                    return ServiceResult<SaleReceiptDto>.Validation("Mã sản phẩm hoặc số lượng không hợp lệ.");
                quantities[productId] = quantities.GetValueOrDefault(productId) + line.Quantity;
                if (quantities[productId] > MaxQuantity)
                    return ServiceResult<SaleReceiptDto>.Validation("Tổng số lượng của sản phẩm vượt giới hạn lưu trữ.");
            }
        }
        catch (OverflowException)
        {
            return ServiceResult<SaleReceiptDto>.Validation("Tổng số lượng vượt giới hạn lưu trữ.");
        }

        // Kiểm tra nhanh ngoài transaction; PK vẫn là chốt chống lặp khi hai request đến đồng thời.
        if (await _db.PhieuBanHangs.AsNoTracking().AnyAsync(x => x.SoPhieuBan == code, cancellationToken))
            return ServiceResult<SaleReceiptDto>.Conflict("Số phiếu đã được sử dụng; không ghi nhận bán hàng lần thứ hai.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            actorCheck = await BackendRules.ValidateActorAsync(_db, actor, cancellationToken);
            if (!actorCheck.Succeeded)
                return ServiceResult<SaleReceiptDto>.Fail(actorCheck.ErrorCode, actorCheck.Errors.ToArray());
            if (await _periodLock.IsDateLockedAsync(today, cancellationToken))
                return ServiceResult<SaleReceiptDto>.Conflict("Kỳ kế toán đã chốt hoặc khóa; không thể lập phiếu bán.");

            var receipt = new PhieuBanHang
            {
                SoPhieuBan = code,
                NgayLap = now,
                TenKhachHang = string.IsNullOrWhiteSpace(customerName) ? null : customerName,
                MaNV_Lap = actor.UserId,
                PhuongThucThanhToan = request.PaymentMethod == PaymentMethod.Cash ? "Tiền mặt" : "Chuyển khoản",
                SoTienNhan = ValidationHelpers.RoundMoney(request.ReceivedAmount)
            };
            var lineDtos = new List<SaleReceiptLineDto>();
            var lockedQuantities = new List<(string ProductCode, decimal Quantity)>();
            var productsForLines = new Dictionary<string, (string Code, string Name, decimal Price)>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in quantities.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            {
                // Khóa cập nhật cùng thứ tự với nghiệp vụ mua để không bán vượt tồn.
                var product = await _db.SanPhams
                    .FromSqlInterpolated($"SELECT * FROM [SANPHAM] WITH (UPDLOCK, HOLDLOCK) WHERE [MaSP] = {pair.Key}")
                    .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
                if (product is null || product.TinhTrang != "Đang kinh doanh")
                    return ServiceResult<SaleReceiptDto>.Validation($"Sản phẩm {pair.Key} không tồn tại hoặc đã ngừng kinh doanh.");
                var type = await _db.LoaiSanPhams.AsNoTracking().Include(x => x.DonViTinh)
                    .SingleAsync(x => x.MaLoaiSP == product.MaLoaiSP, cancellationToken);
                if (!ValidationHelpers.IsQuantityValidForUnit(pair.Value, type.DonViTinh.ChoPhepSoLe) ||
                    (!type.DonViTinh.ChoPhepSoLe && request.Lines.Any(x =>
                        string.Equals(x.ProductId.Trim(), pair.Key, StringComparison.OrdinalIgnoreCase) && decimal.Truncate(x.Quantity) != x.Quantity)))
                    return ServiceResult<SaleReceiptDto>.Validation($"Số lượng {product.TenSP} không phù hợp đơn vị tính.");
                if (product.SoLuongTon < pair.Value)
                    return ServiceResult<SaleReceiptDto>.Conflict($"Sản phẩm {product.TenSP} không đủ tồn kho.");

                var price = ValidationHelpers.CalculateSellingPrice(product.DonGiaMua, type.PhanTramLoiNhuan);
                if (price > MaxMoney)
                    return ServiceResult<SaleReceiptDto>.Validation("Giá vượt giới hạn lưu trữ.");
                productsForLines[pair.Key] = (product.MaSP, product.TenSP, price);
                lockedQuantities.Add((product.MaSP, pair.Value));
            }

            // Làm tròn từng dòng theo thứ tự nhập rồi cộng tổng, kể cả các dòng trùng sản phẩm.
            foreach (var requestLine in request.Lines)
            {
                var product = productsForLines[requestLine.ProductId.Trim()];
                var lineTotal = ValidationHelpers.RoundMoney(product.Price * requestLine.Quantity);
                if (lineTotal > MaxMoney || receipt.TongTien + lineTotal > MaxMoney)
                    return ServiceResult<SaleReceiptDto>.Validation("Giá hoặc tổng tiền vượt giới hạn lưu trữ.");
                receipt.TongTien += lineTotal;
                var lineNumber = receipt.ChiTiets.Count + 1;
                receipt.ChiTiets.Add(new CtPhieuBanHang
                {
                    SoPhieuBan = code, SoDong = lineNumber, MaSP = product.Code,
                    SoLuong = requestLine.Quantity, DonGiaBan = product.Price
                });
                lineDtos.Add(new SaleReceiptLineDto(lineNumber, product.Code, product.Name, requestLine.Quantity, product.Price, lineTotal));
            }

            if (receipt.SoTienNhan < receipt.TongTien ||
                (request.PaymentMethod == PaymentMethod.BankTransfer && receipt.SoTienNhan != receipt.TongTien))
                return ServiceResult<SaleReceiptDto>.Validation("Tiền mặt phải nhận đủ; chuyển khoản phải đúng tổng tiền.");

            _db.PhieuBanHangs.Add(receipt);
            await _db.SaveChangesAsync(cancellationToken);
            foreach (var line in lockedQuantities)
            {
                var affected = await _db.SanPhams.Where(x => x.MaSP == line.ProductCode &&
                        x.TinhTrang == "Đang kinh doanh" && x.SoLuongTon >= line.Quantity)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.SoLuongTon, x => x.SoLuongTon - line.Quantity), cancellationToken);
                if (affected != 1)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    _db.ChangeTracker.Clear();
                    return ServiceResult<SaleReceiptDto>.Conflict("Tồn kho đã thay đổi; toàn bộ phiếu chưa được ghi nhận.");
                }
            }
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<SaleReceiptDto>.Ok(new SaleReceiptDto(code, now, receipt.TenKhachHang, actor.UserId,
                request.PaymentMethod, receipt.TongTien, receipt.SoTienNhan, receipt.SoTienNhan - receipt.TongTien, lineDtos));
        }
        catch (OverflowException)
        {
            _db.ChangeTracker.Clear();
            return ServiceResult<SaleReceiptDto>.Validation("Giá hoặc tổng tiền vượt giới hạn lưu trữ.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            _db.ChangeTracker.Clear();
            return ServiceResult<SaleReceiptDto>.Conflict("Số phiếu đã được ghi nhận; tồn kho không bị trừ lần thứ hai.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsDeadlock(exception))
        {
            _db.ChangeTracker.Clear();
            return ServiceResult<SaleReceiptDto>.Conflict("Dữ liệu đang được cập nhật; hãy thử lại cùng số phiếu.");
        }
    }

    private IQueryable<PhieuBanHang> ReceiptQuery() => _db.PhieuBanHangs.AsNoTracking()
        .Include(x => x.ChiTiets).ThenInclude(x => x.SanPham);

    private static SaleReceiptDto Map(PhieuBanHang receipt) => new(
        receipt.SoPhieuBan, receipt.NgayLap, receipt.TenKhachHang, receipt.MaNV_Lap,
        receipt.PhuongThucThanhToan == "Tiền mặt" ? PaymentMethod.Cash : PaymentMethod.BankTransfer,
        receipt.TongTien, receipt.SoTienNhan, receipt.SoTienNhan - receipt.TongTien,
        receipt.ChiTiets.OrderBy(x => x.SoDong).Select(x => new SaleReceiptLineDto(x.SoDong, x.MaSP,
            x.SanPham.TenSP, x.SoLuong, x.DonGiaBan, ValidationHelpers.RoundMoney(x.SoLuong * x.DonGiaBan))).ToList());
}
