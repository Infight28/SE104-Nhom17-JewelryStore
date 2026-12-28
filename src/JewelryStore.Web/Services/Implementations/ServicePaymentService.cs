using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

public sealed class ServicePaymentService(ApplicationDbContext db, IPeriodLockChecker periodLock,
    ICurrentUserAccessor currentUser, IClock clock) : IServicePaymentService
{
    public async Task<ServiceResult<IReadOnlyList<ServicePaymentDto>>> GetByServiceVoucherIdAsync(string voucherId, CancellationToken ct = default)
    {
        var access = await BackendRules.ValidateActorAsync(db, currentUser.GetCurrentUser(), ct);
        if (!access.Succeeded) return ServiceOrderRules.Failure<IReadOnlyList<ServicePaymentDto>>(access);
        var code = (voucherId ?? string.Empty).Trim();
        if (!await db.PhieuDichVus.AnyAsync(x => x.SoPhieuDV == code, ct))
            return ServiceResult<IReadOnlyList<ServicePaymentDto>>.NotFound("Không tìm thấy phiếu dịch vụ.");
        var payments = await db.ThuTienDichVus.AsNoTracking().Include(x => x.NguoiThu)
            .Where(x => x.SoPhieuDV == code).OrderBy(x => x.NgayThu).ThenBy(x => x.MaPhieuThuDV).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<ServicePaymentDto>>.Ok(payments.Select(ServiceOrderRules.Map).ToList());
    }

    public async Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken ct = default)
    {
        var access = await ServiceOrderRules.ValidateSalesStaffAsync(db, currentUser.GetCurrentUser(), ct);
        return access.Succeeded ? ServiceResult<string>.Ok(ValidationHelpers.CreateVoucherCode("TD"))
            : ServiceOrderRules.Failure<string>(access);
    }

    public Task<ServiceResult<ServicePaymentDto>> CollectPaymentAsync(CollectServicePaymentRequest request, CancellationToken ct = default)
    {
        var code = (request.PaymentCode ?? string.Empty).Trim();
        var orderCode = (request.ServiceVoucherId ?? string.Empty).Trim();
        var now = BackendRules.VietnamNow(clock);
        var today = DateOnly.FromDateTime(now);
        if (!ValidationHelpers.IsVoucherCodeValid(code, "TD") || string.IsNullOrWhiteSpace(orderCode) || orderCode.Length > 20)
            return Task.FromResult(ServiceResult<ServicePaymentDto>.Validation("Mã phiếu thu hoặc phiếu dịch vụ không hợp lệ."));
        if (request.PaymentDate.HasValue && request.PaymentDate.Value != today)
            return Task.FromResult(ServiceResult<ServicePaymentDto>.Validation("Ngày thu phải là ngày hiện tại, không thu hồi tố hoặc ngày tương lai."));
        if (!ServiceOrderRules.FitsMoney(request.Amount)
            || ValidationHelpers.RoundMoney(request.Amount) != request.Amount
            || request.Amount <= 0m)
            return Task.FromResult(ServiceResult<ServicePaymentDto>.Validation("Số tiền thu phải lớn hơn 0, tối đa 2 chữ số thập phân và trong giới hạn tiền tệ."));
        if (!ServiceOrderRules.IsPaymentMethodValid(request.PaymentMethod))
            return Task.FromResult(ServiceResult<ServicePaymentDto>.Validation("Hình thức thanh toán phải là Tiền mặt hoặc Chuyển khoản."));
        var note = ServiceOrderRules.OptionalText(request.Note);
        if (note?.Length > 255)
            return Task.FromResult(ServiceResult<ServicePaymentDto>.Validation("Ghi chú không quá 255 ký tự."));
        var amount = ValidationHelpers.RoundMoney(request.Amount);

        return ServiceOrderRules.WriteAsync(db, async () =>
        {
            var actor = currentUser.GetCurrentUser();
            var access = await ServiceOrderRules.ValidateSalesStaffAsync(db, actor, ct);
            if (!access.Succeeded) return ServiceOrderRules.Failure<ServicePaymentDto>(access);
            // Cùng thứ tự khóa với khi tạo phiếu: đầu phiếu dịch vụ, sau đó mã phiếu thu.
            var order = await ServiceOrderRules.LockOrderAsync(db, orderCode, ct);
            if (order is null) return ServiceResult<ServicePaymentDto>.NotFound("Không tìm thấy phiếu dịch vụ.");
            if (await ServiceOrderRules.LockPaymentAsync(db, code, ct) is not null)
                return ServiceResult<ServicePaymentDto>.Conflict("Mã phiếu thu đã được ghi nhận; không thu lại cùng yêu cầu.");
            if (now < order.NgayLap)
                return ServiceResult<ServicePaymentDto>.Validation("Thời điểm thu không được trước thời điểm lập phiếu dịch vụ.");
            if (await periodLock.IsDateLockedAsync(today, ct))
                return ServiceResult<ServicePaymentDto>.Conflict("Kỳ thu tiền hiện tại đã chốt hoặc khóa.");
            var lines = await db.CtPhieuDichVus.AsNoTracking().Where(x => x.SoPhieuDV == orderCode).ToListAsync(ct);
            if (lines.Count == 0)
                return ServiceResult<ServicePaymentDto>.Conflict("Phiếu dịch vụ thiếu chi tiết; không thể ghi nhận thanh toán.");
            var total = lines.Sum(x => ValidationHelpers.RoundMoney(x.SoLuong * (x.DonGiaDichVu + x.ChiPhiRieng)));
            var collected = await db.ThuTienDichVus.Where(x => x.SoPhieuDV == orderCode).SumAsync(x => x.SoTienThu, ct);
            if (amount > total - collected)
                return ServiceResult<ServicePaymentDto>.Conflict("Số tiền thu vượt số dư còn lại của phiếu dịch vụ.");
            var payment = new ThuTienDichVu
            {
                MaPhieuThuDV = code, SoPhieuDV = orderCode, NgayThu = now, SoTienThu = amount,
                LoaiThu = "Thu phần còn lại", HinhThucThanhToan = request.PaymentMethod,
                MaNV_Thu = actor.UserId, GhiChu = note
            };
            db.ThuTienDichVus.Add(payment);
            await db.SaveChangesAsync(ct);
            var saved = await db.ThuTienDichVus.AsNoTracking().Include(x => x.NguoiThu)
                .SingleAsync(x => x.MaPhieuThuDV == code, ct);
            return ServiceResult<ServicePaymentDto>.Ok(ServiceOrderRules.Map(saved), "Đã ghi nhận khoản thực thu dịch vụ.");
        }, ct);
    }
}
