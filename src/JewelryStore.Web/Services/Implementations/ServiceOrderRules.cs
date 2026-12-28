using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

internal static class ServiceOrderRules
{
    internal const decimal MaxMoney = 99999999999999999.99m;
    internal const string NotDelivered = "Chưa giao";
    internal const string Delivered = "Đã giao";
    internal const string InProgress = "Chưa hoàn thành";
    internal const string Completed = "Hoàn thành";

    internal static ServiceResult<T> Failure<T>(ServiceResult result) =>
        ServiceResult<T>.Fail(result.ErrorCode, result.Errors.ToArray());

    internal static bool IsPaymentMethodValid(string? method) => method is "Tiền mặt" or "Chuyển khoản";
    internal static string? OptionalText(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    // CT_PHIEUDICHVU.GhiChu là NVARCHAR(500).
    internal const int MaxLineNoteLength = 500;

    internal static string? AppendNote(string? current, string? added) =>
        string.IsNullOrEmpty(current) ? added
        : string.IsNullOrEmpty(added) ? current
        : $"{current}\n{added}";

    internal static string NoteTooLongMessage(string? current, string? added)
    {
        // Trừ 1 ký tự xuống dòng ngăn cách hai ghi chú.
        var available = MaxLineNoteLength - (current?.Length ?? 0) - 1;
        return available > 0
            ? $"Ghi chú mới được nối vào ghi chú đã có của hạng mục, tổng cộng không quá {MaxLineNoteLength} ký tự. " +
              $"Ghi chú mới dài {added?.Length ?? 0} ký tự, chỉ còn được nhập tối đa {available} ký tự. Tình trạng chưa được cập nhật."
            : $"Ghi chú đã có của hạng mục đã đạt giới hạn {MaxLineNoteLength} ký tự. " +
              "Hãy để trống ghi chú mới rồi thực hiện lại. Tình trạng chưa được cập nhật.";
    }

    internal static bool FitsMoney(decimal value) => value is >= 0m and <= MaxMoney;

    internal static async Task<ServiceResult> ValidateSalesStaffAsync(ApplicationDbContext db, ActorContext actor, CancellationToken ct)
    {
        var access = await BackendRules.ValidateActorAsync(db, actor, ct);
        if (!access.Succeeded) return access;
        return actor.Role == UserRole.SalesStaff && actor.EffectiveCanCreateSale
            ? ServiceResult.Ok()
            : ServiceResult.Forbidden("Chỉ Nhân viên bán hàng đang làm việc được thực hiện thao tác này.");
    }

    internal static async Task<ServiceResult<T>> WriteAsync<T>(ApplicationDbContext db,
        Func<Task<ServiceResult<T>>> action, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var result = await action();
            if (result.Succeeded) await transaction.CommitAsync(ct);
            else await transaction.RollbackAsync(ct);
            return result;
        }
        catch (Exception ex) when (IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return ServiceResult<T>.Conflict("Dữ liệu vừa được xử lý bởi yêu cầu khác. Hãy tải lại và kiểm tra mã phiếu trước khi gửi lại.");
        }
    }

    private static bool IsWriteConflict(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbUpdateConcurrencyException) return true;
            if (current is SqlException sql && sql.Number is 1205 or 1222 or 2601 or 2627 or 3960) return true;
        }
        return false;
    }

    // Khóa đầu phiếu được dùng chung cho thu tiền và đổi trạng thái để tuần tự hóa cùng một phiếu.
    internal static Task<PhieuDichVu?> LockOrderAsync(ApplicationDbContext db, string code, CancellationToken ct) =>
        db.PhieuDichVus.FromSqlInterpolated($"SELECT * FROM [PHIEUDICHVU] WITH (UPDLOCK, HOLDLOCK) WHERE [SoPhieuDV] = {code}")
            .AsNoTracking().SingleOrDefaultAsync(ct);

    internal static Task<ThuTienDichVu?> LockPaymentAsync(ApplicationDbContext db, string code, CancellationToken ct) =>
        db.ThuTienDichVus.FromSqlInterpolated($"SELECT * FROM [THUTIENDICHVU] WITH (UPDLOCK, HOLDLOCK) WHERE [MaPhieuThuDV] = {code}")
            .AsNoTracking().SingleOrDefaultAsync(ct);

    internal static IQueryable<PhieuDichVu> OrderQuery(ApplicationDbContext db) => db.PhieuDichVus.AsNoTracking()
        .Include(x => x.NguoiLap)
        .Include(x => x.ChiTiets).ThenInclude(x => x.DichVu)
        .Include(x => x.ChiTiets).ThenInclude(x => x.LichSuTinhTrangs).ThenInclude(h => h.NguoiDung)
        .Include(x => x.CacLanThu);

    internal static ServiceOrderDto Map(PhieuDichVu order)
    {
        var lines = order.ChiTiets.OrderBy(x => x.SoDong).Select(x => new ServiceOrderLineDto(
            x.MaChiTiet, x.SoDong, x.MaDichVu, x.DichVu.TenDichVu, x.DonGiaDichVu, x.ChiPhiRieng,
            x.SoLuong, ValidationHelpers.RoundMoney(x.SoLuong * (x.DonGiaDichVu + x.ChiPhiRieng)),
            x.TraTruoc, x.NgayGiaoDuKien, x.TinhTrang, x.GhiChu, x.MoTaMonDo, x.TinhTrangTiepNhan,
            x.LichSuTinhTrangs.OrderBy(h => h.MaLichSu).Select(h => new ServiceStatusHistoryDto(
                h.MaLichSu, h.MaNV, h.ThoiDiemCapNhat, h.TinhTrangCu, h.TinhTrangMoi, h.LyDo)
            {
                EmployeeName = h.NguoiDung?.TenNV
            }).ToList())).ToList();
        return new ServiceOrderDto(order.SoPhieuDV, order.NgayLap, order.TenKhachHang, order.SoDienThoai,
            order.TiLeTraTruocApDung, order.MaNV_Lap, order.NguoiLap.TenNV,
            lines.Sum(x => x.LineTotal), lines.Sum(x => x.PrepaidAmount), order.CacLanThu.Sum(x => x.SoTienThu),
            lines.Count > 0 && lines.All(x => x.LineStatus == Delivered) ? Completed : InProgress, lines);
    }

    internal static ServicePaymentDto Map(ThuTienDichVu payment) => new(payment.MaPhieuThuDV,
        payment.SoPhieuDV, payment.NgayThu, payment.SoTienThu, payment.LoaiThu,
        payment.HinhThucThanhToan, payment.MaNV_Thu, payment.NguoiThu.TenNV, payment.GhiChu);
}
