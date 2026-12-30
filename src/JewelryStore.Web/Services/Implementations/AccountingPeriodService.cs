using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Inventory;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

public sealed class AccountingPeriodService(ApplicationDbContext db, ICurrentUserAccessor currentUser,
    IClock clock) : IAccountingPeriodService
{
    private const decimal MaxQuantity = 999999999999999.999m;
    private const decimal MaxMoney = 99999999999999999.99m;

    public async Task<ServiceResult<AccountingPeriodDto>> GetPeriodAsync(int year, int month, CancellationToken cancellationToken = default)
    {
        var access = await CheckManagerAsync(cancellationToken);
        if (!access.Succeeded) return Failure(access);
        if (!TryMonth(year, month, out _)) return ServiceResult<AccountingPeriodDto>.Validation("Tháng/năm kế toán không hợp lệ.");
        var period = await db.KyKeToans.AsNoTracking().Include(x => x.NguoiChot)
            .SingleOrDefaultAsync(x => x.Nam == year && x.Thang == month, cancellationToken);
        return ServiceResult<AccountingPeriodDto>.Ok(period is null ? new(null, year, month, "Mở", null, null, null, null) : Map(period));
    }

    public async Task<ServiceResult<AccountingPeriodDto>> ChangeStatusAsync(ChangePeriodStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await ChangeStatusCoreAsync(request, cancellationToken);
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            // The core method's transaction is disposed before this conflict is returned.
            db.ChangeTracker.Clear();
            return ServiceResult<AccountingPeriodDto>.Conflict("Dữ liệu đang được cập nhật; hãy tải lại và thử chốt/khóa kỳ.");
        }
    }

    private async Task<ServiceResult<AccountingPeriodDto>> ChangeStatusCoreAsync(ChangePeriodStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryMonth(request.Year, request.Month, out var start))
            return ServiceResult<AccountingPeriodDto>.Validation("Tháng/năm kế toán không hợp lệ.");
        if (request.TargetStatus is not ("Đã chốt" or "Đã khóa"))
            return ServiceResult<AccountingPeriodDto>.Validation("Chỉ chuyển kỳ Mở sang Đã chốt, rồi Đã chốt sang Đã khóa; không mở lại kỳ đã chốt/khóa.");
        var note = string.IsNullOrWhiteSpace(request.Reason)
            ? null
            : request.Reason.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
        if (note?.Length > 255) return ServiceResult<AccountingPeriodDto>.Validation("Ghi chú kỳ kế toán không quá 255 ký tự.");
        var now = BackendRules.VietnamNow(clock);
        if (start > now)
            return ServiceResult<AccountingPeriodDto>.Validation("Không chốt hoặc khóa kỳ tương lai.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var access = await CheckManagerAsync(cancellationToken);
        if (!access.Succeeded) return Failure(access);
        // Các lần chuyển kỳ tuần tự. HOLDLOCK cũng bảo vệ khoảng khóa khi chưa có dòng kỳ.
        var periods = await db.KyKeToans.FromSqlRaw("SELECT * FROM [KYKETOAN] WITH (UPDLOCK, HOLDLOCK)")
            .AsNoTracking().ToListAsync(cancellationToken);
        var period = periods.SingleOrDefault(x => x.Nam == request.Year && x.Thang == request.Month);
        var status = period?.TrangThai ?? "Mở";

        if (request.TargetStatus == "Đã khóa")
        {
            if (period is null || status != "Đã chốt")
                return ServiceResult<AccountingPeriodDto>.Conflict("Chỉ được khóa kỳ đã chốt; kỳ đang mở hoặc đã khóa không thể xử lý lại.");
            if (period.NgayChot is null || now < period.NgayChot)
                return ServiceResult<AccountingPeriodDto>.Validation("Thời điểm khóa không được trước thời điểm chốt.");
            var changed = await db.KyKeToans.Where(x => x.MaKy == period.MaKy && x.TrangThai == "Đã chốt")
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, "Đã khóa")
                    .SetProperty(x => x.NgayKhoa, (DateTime?)now)
                    .SetProperty(x => x.GhiChu, note ?? period.GhiChu), cancellationToken);
            if (changed != 1) return ServiceResult<AccountingPeriodDto>.Conflict("Kỳ kế toán đã thay đổi; hãy tải lại.");
            var locked = await db.KyKeToans.AsNoTracking().Include(x => x.NguoiChot)
                .SingleAsync(x => x.MaKy == period.MaKy, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<AccountingPeriodDto>.Ok(Map(locked), "Đã khóa kỳ; giữ nguyên số liệu đã chốt.");
        }

        if (status != "Mở") return ServiceResult<AccountingPeriodDto>.Conflict("Kỳ đã chốt hoặc khóa; không tạo lại hoặc thay đổi số liệu.");
        var monthIndex = request.Year * 12 + request.Month;
        if (periods.Any(x => x.TrangThai != "Mở" && x.Nam * 12 + x.Thang > monthIndex))
            return ServiceResult<AccountingPeriodDto>.Conflict("Đã có kỳ sau được chốt; không chốt ngược thứ tự làm thay đổi tồn đầu kỳ đã lưu.");

        // Chỉ xét sau kỳ chốt gần nhất: tháng đã bị bỏ qua trước đó không chốt được nữa, không để nó chặn mãi các kỳ sau.
        var openFrom = periods.Where(x => x.TrangThai != "Mở")
            .Select(x => new DateTime(x.Nam, x.Thang, 1).AddMonths(1)).DefaultIfEmpty(DateTime.MinValue).Max();
        var pendingStocktake = await db.PhieuKiemKes.AsNoTracking()
            .Where(x => x.TrangThaiXacNhan == "Chờ xác nhận" && x.NgayKiemKe >= openFrom && x.NgayKiemKe < start.AddMonths(1))
            .OrderBy(x => x.NgayKiemKe).Select(x => x.SoPhieuKK).FirstOrDefaultAsync(cancellationToken);
        if (pendingStocktake is not null)
            return ServiceResult<AccountingPeriodDto>.Conflict($"Phiếu kiểm kê {pendingStocktake} còn chờ xác nhận; hãy xác nhận hoặc từ chối trước khi chốt vì sau khi chốt sẽ không xử lý được.");
        var pendingPurchase = await db.PhieuMuaHangs.AsNoTracking()
            .Where(x => x.TrangThaiXuLy == "Chờ duyệt" && x.NgayLap >= openFrom && x.NgayLap < start.AddMonths(1))
            .OrderBy(x => x.NgayLap).Select(x => x.SoPhieuMua).FirstOrDefaultAsync(cancellationToken);
        if (pendingPurchase is not null)
            return ServiceResult<AccountingPeriodDto>.Conflict($"Phiếu mua {pendingPurchase} còn chờ duyệt; hãy duyệt hoặc từ chối trước khi chốt vì sau khi chốt sẽ không xử lý được.");
        var skipped = await db.PhieuBanHangs.Where(x => x.NgayLap >= openFrom && x.NgayLap < start).Select(x => (DateTime?)x.NgayLap)
            .Concat(db.PhieuMuaHangs.Where(x => x.TrangThaiXuLy == "Đã duyệt" && x.NgayXuLy >= openFrom && x.NgayXuLy < start).Select(x => x.NgayXuLy))
            .Concat(db.ThuTienDichVus.Where(x => x.NgayThu >= openFrom && x.NgayThu < start).Select(x => (DateTime?)x.NgayThu))
            .MinAsync(cancellationToken);
        if (skipped is not null)
            return ServiceResult<AccountingPeriodDto>.Conflict($"Tháng {skipped:MM'/'yyyy} có giao dịch nhưng chưa chốt; hãy chốt lần lượt từ tháng đó.");

        var inventory = await InventoryQueries.ReadLiveAsync(db, start, start.AddMonths(1), cancellationToken);
        var unitRules = await db.SanPhams.AsNoTracking().Select(x => new { x.MaSP, x.LoaiSanPham.DonViTinh.ChoPhepSoLe })
            .ToDictionaryAsync(x => x.MaSP, x => x.ChoPhepSoLe, cancellationToken);
        if (inventory.Any(x => x.OpeningQuantity < 0 || x.PurchasedQuantity < 0 || x.SoldQuantity < 0 || x.ClosingQuantity < 0 ||
            x.OpeningQuantity > MaxQuantity || x.PurchasedQuantity > MaxQuantity || x.SoldQuantity > MaxQuantity || x.ClosingQuantity > MaxQuantity ||
            x.ClosingQuantity != x.OpeningQuantity + x.PurchasedQuantity - x.SoldQuantity ||
            !ValidQuantity(x.OpeningQuantity, unitRules[x.ProductCode]) || !ValidQuantity(x.PurchasedQuantity, unitRules[x.ProductCode]) ||
            !ValidQuantity(x.SoldQuantity, unitRules[x.ProductCode]) || !ValidQuantity(x.ClosingQuantity, unitRules[x.ProductCode])))
            return ServiceResult<AccountingPeriodDto>.Validation("Số liệu tồn kho không hợp lệ; chưa thể chốt kỳ.");
        var revenue = await RevenueSnapshotQueries.ReadLiveAsync(db, start, start.AddMonths(1), cancellationToken);
        if (revenue.Any(x => x.SaleRevenue < 0 || x.ServiceRevenue < 0 || x.SaleRevenue + x.ServiceRevenue > MaxMoney))
            return ServiceResult<AccountingPeriodDto>.Validation("Tổng doanh thu ngày vượt giới hạn lưu trữ hoặc không hợp lệ.");

        if (period is null)
        {
            period = new KyKeToan { Nam = request.Year, Thang = request.Month };
            db.KyKeToans.Add(period);
        }
        else
        {
            // Kỳ Mở không có snapshot; không ghi đè dữ liệu bất thường đã tồn tại.
            if (await db.BaoCaoTonKhoThangs.AnyAsync(x => x.MaKy == period.MaKy, cancellationToken) ||
                await db.BaoCaoDoanhThuNgays.AnyAsync(x => x.MaKy == period.MaKy, cancellationToken))
                return ServiceResult<AccountingPeriodDto>.Conflict("Kỳ Mở đang có số liệu chốt; cần kiểm tra dữ liệu trước khi tiếp tục.");
            db.KyKeToans.Attach(period);
        }
        period.TrangThai = "Đã chốt";
        period.MaNV_Chot = currentUser.GetCurrentUser().UserId;
        period.NgayChot = now;
        period.NgayKhoa = null;
        period.GhiChu = note ?? period.GhiChu;
        period.BaoCaoTonKhos = inventory.Select(x => new BaoCaoTonKhoThang
        {
            MaSP = x.ProductCode, TonDau = x.OpeningQuantity, SoLuongMua = x.PurchasedQuantity,
            SoLuongBan = x.SoldQuantity, TonCuoi = x.ClosingQuantity
        }).ToList();
        period.BaoCaoDoanhThus = revenue.Select(x => new BaoCaoDoanhThuNgay
        {
            Ngay = x.Date, SoGiaoDichBan = x.SaleCount, DoanhThuBan = x.SaleRevenue,
            SoGiaoDichDV = x.ServiceReceiptCount, DoanhThuDV = x.ServiceRevenue,
            TongDoanhThuNgay = x.SaleRevenue + x.ServiceRevenue
        }).ToList();
        await db.SaveChangesAsync(cancellationToken);
        var saved = await db.KyKeToans.AsNoTracking().Include(x => x.NguoiChot)
            .SingleAsync(x => x.MaKy == period.MaKy, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<AccountingPeriodDto>.Ok(Map(saved), "Đã chốt tồn kho và doanh thu trong cùng giao dịch.");
    }

    private async Task<ServiceResult> CheckManagerAsync(CancellationToken cancellationToken)
    {
        var actor = currentUser.GetCurrentUser();
        var access = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
        if (!access.Succeeded) return access;
        return actor.EffectiveCanManagePeriods ? ServiceResult.Ok() : ServiceResult.Forbidden("Chỉ quản lý có quyền xem hoặc chốt/khóa kỳ kế toán.");
    }

    private static bool TryMonth(int year, int month, out DateTime start)
    {
        if (!ValidationHelpers.TryParseYearMonth($"{year:D4}-{month:D2}", out var first, out _, out _))
        { start = default; return false; }
        start = first.ToDateTime(TimeOnly.MinValue);
        return true;
    }

    private static AccountingPeriodDto Map(KyKeToan period) => new(period.MaKy, period.Nam, period.Thang,
        period.TrangThai, period.MaNV_Chot, period.NgayChot, period.NgayKhoa, period.GhiChu)
    {
        ClosedByName = period.NguoiChot?.TenNV
    };

    private static bool ValidQuantity(decimal quantity, bool allowDecimal) =>
        quantity == 0m || ValidationHelpers.IsQuantityValidForUnit(quantity, allowDecimal);

    private static ServiceResult<AccountingPeriodDto> Failure(ServiceResult result) =>
        ServiceResult<AccountingPeriodDto>.Fail(result.ErrorCode, result.Errors.ToArray());
}
