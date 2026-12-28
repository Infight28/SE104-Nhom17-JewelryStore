using System.Globalization;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

public sealed class ServiceOrderService(ApplicationDbContext db, IPeriodLockChecker periodLock,
    ICurrentUserAccessor currentUser, IClock clock) : IServiceOrderService
{
    public async Task<ServiceResult<IReadOnlyList<ServiceOrderDto>>> SearchAsync(
        ServiceOrderFilterRequest? filter = null, CancellationToken ct = default)
    {
        var access = await BackendRules.ValidateActorAsync(db, currentUser.GetCurrentUser(), ct);
        if (!access.Succeeded) return ServiceOrderRules.Failure<IReadOnlyList<ServiceOrderDto>>(access);
        if (filter?.FromDate > filter?.ToDate)
            return ServiceResult<IReadOnlyList<ServiceOrderDto>>.Validation("Từ ngày không được lớn hơn đến ngày.");
        if (!string.IsNullOrWhiteSpace(filter?.ProgressStatus) &&
            filter.ProgressStatus is not (ServiceOrderRules.Completed or ServiceOrderRules.InProgress))
            return ServiceResult<IReadOnlyList<ServiceOrderDto>>.Validation("Tình trạng phiếu dịch vụ không hợp lệ.");

        // Tách truy vấn: ghép dòng, lịch sử và lần thu trong một SQL nhân số dòng trả về khi danh sách dài.
        var query = ServiceOrderRules.OrderQuery(db).AsSplitQuery();
        if (filter?.FromDate is { } from) query = query.Where(x => x.NgayLap >= from.ToDateTime(TimeOnly.MinValue));
        if (filter?.ToDate is { } to && to < DateOnly.MaxValue)
        {
            var endExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.NgayLap < endExclusive);
        }
        if (!string.IsNullOrWhiteSpace(filter?.Query))
        {
            var term = filter.Query.Trim();
            var phone = ValidationHelpers.PhoneSearchDigits(term);
            query = query.Where(x => x.SoPhieuDV.Contains(term) || x.TenKhachHang.Contains(term) || (phone != "" && x.SoDienThoai.Contains(phone)));
        }
        if (filter?.ProgressStatus == ServiceOrderRules.Completed)
            query = query.Where(x => x.ChiTiets.Any() && x.ChiTiets.All(l => l.TinhTrang == ServiceOrderRules.Delivered));
        if (filter?.ProgressStatus == ServiceOrderRules.InProgress)
            query = query.Where(x => !x.ChiTiets.Any() || x.ChiTiets.Any(l => l.TinhTrang != ServiceOrderRules.Delivered));
        var orders = await query.OrderByDescending(x => x.NgayLap).ThenByDescending(x => x.SoPhieuDV).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<ServiceOrderDto>>.Ok(orders.Select(ServiceOrderRules.Map).ToList());
    }

    public async Task<ServiceResult<ServiceOrderDto>> GetByIdAsync(string voucherId, CancellationToken ct = default)
    {
        var access = await BackendRules.ValidateActorAsync(db, currentUser.GetCurrentUser(), ct);
        if (!access.Succeeded) return ServiceOrderRules.Failure<ServiceOrderDto>(access);
        var code = (voucherId ?? string.Empty).Trim();
        var order = await ServiceOrderRules.OrderQuery(db).SingleOrDefaultAsync(x => x.SoPhieuDV == code, ct);
        return order is null ? ServiceResult<ServiceOrderDto>.NotFound("Không tìm thấy phiếu dịch vụ.")
            : ServiceResult<ServiceOrderDto>.Ok(ServiceOrderRules.Map(order));
    }

    public async Task<ServiceResult<string>> GetNewCodeAsync(CancellationToken ct = default)
    {
        var access = await ServiceOrderRules.ValidateSalesStaffAsync(db, currentUser.GetCurrentUser(), ct);
        return access.Succeeded ? ServiceResult<string>.Ok(ValidationHelpers.CreateVoucherCode("DV"))
            : ServiceOrderRules.Failure<string>(access);
    }

    public Task<ServiceResult<ServiceOrderDto>> CreateAsync(CreateServiceOrderRequest request, CancellationToken ct = default)
    {
        var code = (request.VoucherCode ?? string.Empty).Trim();
        var now = BackendRules.VietnamNow(clock);
        var today = DateOnly.FromDateTime(now);
        if (!ValidationHelpers.IsVoucherCodeValid(code, "DV"))
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Mã phiếu dịch vụ không hợp lệ; lấy mã mới và giữ nguyên mã khi gửi lại yêu cầu."));
        if (request.VoucherDate.HasValue && request.VoucherDate.Value != today)
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Phiếu dịch vụ được lập trong ngày hiện tại, không nhập hồi tố hoặc ngày tương lai."));
        var customerName = ServiceOrderRules.OptionalText(request.CustomerName);
        if (customerName is null || customerName.Length > 100)
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Tên khách hàng phải có nội dung và không quá 100 ký tự."));
        if (!ValidationHelpers.IsValidVietnamPhone(request.CustomerPhone, required: true))
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Số điện thoại khách hàng không hợp lệ."));
        if (!ServiceOrderRules.IsPaymentMethodValid(request.PaymentMethod))
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Hình thức thanh toán phải là Tiền mặt hoặc Chuyển khoản."));

        return ServiceOrderRules.WriteAsync(db, async () =>
        {
            var actor = currentUser.GetCurrentUser();
            var access = await ServiceOrderRules.ValidateSalesStaffAsync(db, actor, ct);
            if (!access.Succeeded) return ServiceOrderRules.Failure<ServiceOrderDto>(access);
            if (await ServiceOrderRules.LockOrderAsync(db, code, ct) is not null)
                return ServiceResult<ServiceOrderDto>.Conflict("Mã phiếu dịch vụ đã được ghi nhận; không lập lại cùng yêu cầu.");
            if (await periodLock.IsDateLockedAsync(today, ct))
                return ServiceResult<ServiceOrderDto>.Conflict("Kỳ hiện tại đã chốt hoặc khóa; không thể lập phiếu dịch vụ.");
            var settings = await db.ThamSos.AsNoTracking().SingleOrDefaultAsync(x => x.MaThamSo == 1, ct);
            if (settings is null || settings.TiLeTraTruoc is < 0m or > 1m)
                return ServiceResult<ServiceOrderDto>.Conflict("Thiếu cấu hình tỷ lệ trả trước hợp lệ; Quản lý cần kiểm tra THAMSO.");
            var validated = await ValidateLinesAsync(code, today, settings.TiLeTraTruoc, request.Lines, ct);
            if (!validated.Succeeded) return ServiceOrderRules.Failure<ServiceOrderDto>(validated);
            var validatedLines = validated.Data ?? throw new InvalidOperationException("Kết quả kiểm tra thiếu chi tiết dịch vụ.");
            var totalPrepaid = validatedLines.Sum(x => x.TraTruoc);
            var paymentCode = (request.InitialPaymentCode ?? string.Empty).Trim();
            if (totalPrepaid > 0m)
            {
                if (!ValidationHelpers.IsVoucherCodeValid(paymentCode, "TD"))
                    return ServiceResult<ServiceOrderDto>.Validation("Cần mã phiếu thu hợp lệ để ghi nhận số tiền trả trước.");
                if (await ServiceOrderRules.LockPaymentAsync(db, paymentCode, ct) is not null)
                    return ServiceResult<ServiceOrderDto>.Conflict("Mã phiếu thu đã tồn tại; không ghi nhận lại khoản tiền này.");
            }
            var order = new PhieuDichVu
            {
                SoPhieuDV = code, NgayLap = now, TenKhachHang = customerName,
                SoDienThoai = ValidationHelpers.NormalizePhone(request.CustomerPhone), MaNV_Lap = actor.UserId,
                TiLeTraTruocApDung = settings.TiLeTraTruoc, ChiTiets = validatedLines
            };
            if (totalPrepaid > 0m)
                order.CacLanThu.Add(new ThuTienDichVu
                {
                    MaPhieuThuDV = paymentCode, SoPhieuDV = code, NgayThu = now, SoTienThu = totalPrepaid,
                    LoaiThu = "Thu trả trước", HinhThucThanhToan = request.PaymentMethod, MaNV_Thu = actor.UserId
                });
            db.PhieuDichVus.Add(order);
            await db.SaveChangesAsync(ct);
            return ServiceResult<ServiceOrderDto>.Ok(await LoadDtoAsync(code, ct), "Đã lưu phiếu dịch vụ và khoản trả trước thực thu.");
        }, ct);
    }

    public Task<ServiceResult<ServiceOrderDto>> DeliverLineAsync(string voucherId, long lineId,
        DeliverServiceLineRequest request, CancellationToken ct = default) =>
        ChangeStatusAsync(voucherId, lineId, false, request.ActionDate, null, request.Note, ct);

    public Task<ServiceResult<ServiceOrderDto>> RevertLineStatusAsync(string voucherId, long lineId,
        RevertServiceLineRequest request, CancellationToken ct = default) =>
        ChangeStatusAsync(voucherId, lineId, true, request.ActionDate, request.Reason, request.Note, ct);

    private Task<ServiceResult<ServiceOrderDto>> ChangeStatusAsync(string voucherId, long lineId,
        bool reverse, DateOnly? actionDate, string? reason, string? note, CancellationToken ct)
    {
        var code = (voucherId ?? string.Empty).Trim();
        var now = BackendRules.VietnamNow(clock);
        var today = DateOnly.FromDateTime(now);
        reason = ServiceOrderRules.OptionalText(reason);
        note = ServiceOrderRules.OptionalText(note);
        if (actionDate.HasValue && actionDate.Value != today)
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Ngày cập nhật phải là ngày hiện tại."));
        if (lineId <= 0 || code.Length == 0 || code.Length > 20)
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Phiếu hoặc dòng dịch vụ không hợp lệ."));
        if (reverse && (reason is null || reason.Length > 500))
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Chuyển ngược phải có lý do và không quá 500 ký tự."));
        if (note?.Length > 500)
            return Task.FromResult(ServiceResult<ServiceOrderDto>.Validation("Ghi chú không quá 500 ký tự."));
        return ServiceOrderRules.WriteAsync(db, async () =>
        {
            var actor = currentUser.GetCurrentUser();
            var access = await ServiceOrderRules.ValidateSalesStaffAsync(db, actor, ct);
            if (!access.Succeeded) return ServiceOrderRules.Failure<ServiceOrderDto>(access);
            if (reverse && !await db.NguoiDungs.AsNoTracking()
                    .AnyAsync(x => x.MaNV == actor.UserId
                        && x.VaiTro == AuthConstants.Sales
                        && x.TinhTrang == AuthConstants.ActiveStatus
                        && x.CoQuyenChuyenNguoc, ct))
                return ServiceResult<ServiceOrderDto>.Forbidden("Chỉ Nhân viên bán hàng đang làm việc được cấp quyền chuyển ngược mới có thể thực hiện thao tác này.");
            var order = await ServiceOrderRules.LockOrderAsync(db, code, ct);
            if (order is null) return ServiceResult<ServiceOrderDto>.NotFound("Không tìm thấy phiếu dịch vụ.");
            if (now < order.NgayLap)
                return ServiceResult<ServiceOrderDto>.Validation("Thời điểm cập nhật không được trước thời điểm lập phiếu.");
            // Giao/trả là sự kiện mới. Phiếu của kỳ trước vẫn được tiếp tục xử lý trong kỳ hiện tại đang mở.
            if (await periodLock.IsDateLockedAsync(today, ct))
                return ServiceResult<ServiceOrderDto>.Conflict("Kỳ hiện tại đã chốt hoặc khóa; không thể cập nhật tình trạng.");
            var line = await db.CtPhieuDichVus.AsNoTracking().SingleOrDefaultAsync(x => x.MaChiTiet == lineId && x.SoPhieuDV == code, ct);
            if (line is null) return ServiceResult<ServiceOrderDto>.NotFound("Không tìm thấy dòng dịch vụ trong phiếu.");
            var oldStatus = reverse ? ServiceOrderRules.Delivered : ServiceOrderRules.NotDelivered;
            var newStatus = reverse ? ServiceOrderRules.NotDelivered : ServiceOrderRules.Delivered;
            if (line.TinhTrang != oldStatus)
                return ServiceResult<ServiceOrderDto>.Conflict("Tình trạng dòng đã thay đổi; hãy tải lại trước khi thao tác.");
            if (await db.LichSuTinhTrangs.AnyAsync(x => x.MaChiTiet == lineId && x.ThoiDiemCapNhat > now, ct))
                return ServiceResult<ServiceOrderDto>.Validation("Thời điểm cập nhật không được trước lịch sử đã ghi nhận.");
            // Nối vào ghi chú đã có (ghi chú lúc tiếp nhận, các lần giao/chuyển ngược trước), không ghi đè.
            var updatedNote = ServiceOrderRules.AppendNote(line.GhiChu, note);
            if (updatedNote?.Length > ServiceOrderRules.MaxLineNoteLength)
                return ServiceResult<ServiceOrderDto>.Validation(ServiceOrderRules.NoteTooLongMessage(line.GhiChu, note));
            var changed = await db.CtPhieuDichVus.Where(x => x.MaChiTiet == lineId && x.SoPhieuDV == code && x.TinhTrang == oldStatus)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.TinhTrang, newStatus).SetProperty(x => x.GhiChu, updatedNote), ct);
            if (changed != 1) return ServiceResult<ServiceOrderDto>.Conflict("Dòng dịch vụ vừa được cập nhật bởi yêu cầu khác.");
            db.LichSuTinhTrangs.Add(new LichSuTinhTrang
            {
                MaChiTiet = lineId, MaNV = actor.UserId, ThoiDiemCapNhat = now,
                TinhTrangCu = oldStatus, TinhTrangMoi = newStatus, LyDo = reverse ? reason : null
            });
            await db.SaveChangesAsync(ct);
            return ServiceResult<ServiceOrderDto>.Ok(await LoadDtoAsync(code, ct), "Đã cập nhật tình trạng và lưu lịch sử.");
        }, ct);
    }

    private async Task<ServiceResult<List<CtPhieuDichVu>>> ValidateLinesAsync(string code, DateOnly today,
        decimal ratio, List<ServiceOrderLineRequest>? requests, CancellationToken ct)
    {
        if (requests is null || requests.Count == 0)
            return ServiceResult<List<CtPhieuDichVu>>.Validation("Phiếu dịch vụ phải có ít nhất một dòng.");
        var lines = new List<CtPhieuDichVu>();
        decimal total = 0;
        for (var index = 0; index < requests.Count; index++)
        {
            var item = requests[index];
            if (item is null || string.IsNullOrWhiteSpace(item.ServiceTypeId) || item.ServiceTypeId.Trim().Length > 20)
                return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: cần mã dịch vụ hợp lệ.");
            var serviceId = item.ServiceTypeId.Trim();
            var type = await db.DichVus.AsNoTracking().SingleOrDefaultAsync(x => x.MaDichVu == serviceId, ct);
            if (type is null || type.TinhTrang != "Đang hoạt động")
                return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: dịch vụ không tồn tại hoặc đã ngừng hoạt động.");
            if (item.Quantity <= 0)
                return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: số lượng dịch vụ phải là số nguyên dương.");
            if (item.DeliveryDate < today)
                return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: ngày giao dự kiến không được trước ngày lập phiếu.");
            if (!ServiceOrderRules.FitsMoney(item.ExtraCost) || ValidationHelpers.RoundMoney(item.ExtraCost) != item.ExtraCost
                || !ServiceOrderRules.FitsMoney(item.PrepaidAmount) || ValidationHelpers.RoundMoney(item.PrepaidAmount) != item.PrepaidAmount)
                return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: chi phí và trả trước phải không âm, tối đa 2 chữ số thập phân và trong giới hạn tiền tệ.");
            var description = ServiceOrderRules.OptionalText(item.ItemDescription);
            var condition = ServiceOrderRules.OptionalText(item.IntakeCondition);
            var note = ServiceOrderRules.OptionalText(item.Note);
            if (description?.Length > 500 || condition?.Length > 500 || note?.Length > 500)
                return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: mô tả, tình trạng tiếp nhận và ghi chú không quá 500 ký tự.");
            if ((description is null) != (condition is null) || (description is not null && item.Quantity != 1))
                return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: khi nhận giữ đồ, số lượng phải bằng 1 và cần đủ mô tả, tình trạng tiếp nhận.");
            var price = ValidationHelpers.RoundMoney(type.DonGiaCoBan);
            var extra = ValidationHelpers.RoundMoney(item.ExtraCost);
            var prepaid = ValidationHelpers.RoundMoney(item.PrepaidAmount);
            try
            {
                var unitPrice = ValidationHelpers.RoundMoney(checked(price + extra));
                var lineTotal = ValidationHelpers.RoundMoney(checked(unitPrice * item.Quantity));
                total = checked(total + lineTotal);
                if (!ServiceOrderRules.FitsMoney(unitPrice) || !ServiceOrderRules.FitsMoney(lineTotal) || !ServiceOrderRules.FitsMoney(total))
                    return ServiceResult<List<CtPhieuDichVu>>.Validation("Tổng giá trị phiếu vượt giới hạn tiền tệ.");
                var minimumPrepaid = decimal.Ceiling(ratio * lineTotal * 100m) / 100m;
                if (prepaid < minimumPrepaid || prepaid > lineTotal)
                {
                    var vn = CultureInfo.GetCultureInfo("vi-VN");
                    return ServiceResult<List<CtPhieuDichVu>>.Validation($"Dòng {index + 1}: trả trước phải từ {minimumPrepaid.ToString("N2", vn)} đ đến {lineTotal.ToString("N2", vn)} đ.");
                }
            }
            catch (OverflowException)
            {
                return ServiceResult<List<CtPhieuDichVu>>.Validation("Số lượng hoặc giá làm tổng tiền vượt giới hạn tiền tệ.");
            }
            lines.Add(new CtPhieuDichVu
            {
                SoPhieuDV = code, SoDong = index + 1, MaDichVu = type.MaDichVu, DonGiaDichVu = price,
                ChiPhiRieng = extra, SoLuong = item.Quantity, TraTruoc = prepaid,
                NgayGiaoDuKien = item.DeliveryDate, TinhTrang = ServiceOrderRules.NotDelivered,
                GhiChu = note, MoTaMonDo = description, TinhTrangTiepNhan = condition
            });
        }
        return ServiceResult<List<CtPhieuDichVu>>.Ok(lines);
    }

    private async Task<ServiceOrderDto> LoadDtoAsync(string code, CancellationToken ct) =>
        ServiceOrderRules.Map(await ServiceOrderRules.OrderQuery(db).SingleAsync(x => x.SoPhieuDV == code, ct));
}
