using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Contracts;

namespace JewelryStore.Web.Services.Implementations;

public sealed class ServiceOrderService(
    IServiceOrderRepository orderRepository,
    IServicePaymentRepository paymentRepository,
    IServiceCatalogProvider catalogProvider,
    IAccountingPeriodService periodService,
    IUnitOfWork unitOfWork) : IServiceOrderService
{
    public async Task<IReadOnlyList<ServiceOrderDto>> SearchAsync(
        ServiceOrderFilterRequest filter,
        CancellationToken ct = default)
    {
        var all = await orderRepository.GetAllAsync(ct);
        IEnumerable<ServiceOrderDto> query = all;

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var kw = filter.Query.Trim();
            query = query.Where(o =>
                o.VoucherId.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                o.CustomerName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                o.CustomerPhone.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.ApprovalStatus))
        {
            query = query.Where(o => string.Equals(o.ApprovalStatus, filter.ApprovalStatus, StringComparison.Ordinal));
        }

        if (!string.IsNullOrWhiteSpace(filter.ProgressStatus))
        {
            query = query.Where(o => string.Equals(o.ProgressStatus, filter.ProgressStatus, StringComparison.Ordinal));
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(o => o.VoucherDate >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(o => o.VoucherDate <= filter.ToDate.Value);
        }

        return query
            .OrderByDescending(o => o.VoucherDate)
            .ThenByDescending(o => o.VoucherId, StringComparer.Ordinal)
            .ToList();
    }

    public Task<ServiceOrderDto?> GetByIdAsync(string voucherId, CancellationToken ct = default) =>
        orderRepository.GetByIdAsync(voucherId, ct);

    public async Task<ServiceOperationResult<ServiceOrderDto>> CreateAsync(
        ActorContext actor,
        CreateServiceOrderRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.ServiceCreate))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Bạn không có quyền lập phiếu dịch vụ (chỉ Nhân viên bán hàng được cấp quyền).");
        }

        if (await periodService.IsDateLockedAsync(request.VoucherDate, ct))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                $"Kỳ kế toán {request.VoucherDate.Month:D2}/{request.VoucherDate.Year} đã khóa, không thể lập phiếu dịch vụ.");
        }

        var minPrepayPercent = await catalogProvider.GetMinPrepayPercentAsync(ct);
        var validation = await BuildAndValidateLinesAsync(
            request.CustomerName,
            request.CustomerPhone,
            request.PaymentMethod,
            request.VoucherDate,
            minPrepayPercent,
            request.Lines,
            ct);

        if (!validation.Ok || validation.Data is null)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(validation.Message);
        }

        var voucherId = await orderRepository.GenerateNextVoucherIdAsync(ct);
        var order = new ServiceOrderDto
        {
            VoucherId = voucherId,
            VoucherDate = request.VoucherDate,
            CustomerName = request.CustomerName.Trim(),
            CustomerPhone = validation.Data.NormalizedPhone,
            MinPrepayPercent = minPrepayPercent,
            ApprovalStatus = VoucherApprovalStatuses.Pending,
            ProgressStatus = ServiceProgressStatuses.InProgress,
            CreatorId = actor.EmployeeId,
            CreatorName = actor.FullName,
            Lines = validation.Data.Lines
        };

        await orderRepository.AddAsync(order, ct);
        if (order.TotalPrepaid > 0m)
        {
            await AddPrepaymentAsync(actor, order, request.PaymentMethod, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);

        return ServiceOperationResult<ServiceOrderDto>.Success(
            order,
            $"Đã lập phiếu dịch vụ {order.VoucherId} (chờ duyệt).",
            order.VoucherId);
    }

    public async Task<ServiceOperationResult<ServiceOrderDto>> UpdateAsync(
        ActorContext actor,
        UpdateServiceOrderRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.ServiceCreate))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Bạn không có quyền sửa phiếu dịch vụ.");
        }

        var existing = await orderRepository.GetByIdAsync(request.VoucherId, ct);
        if (existing is null)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail("Không tìm thấy phiếu dịch vụ cần sửa.");
        }

        if (existing.ApprovalStatus != VoucherApprovalStatuses.Pending)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                $"Chỉ được sửa phiếu dịch vụ ở trạng thái '{VoucherApprovalStatuses.Pending}'.");
        }

        if (await periodService.IsDateLockedAsync(existing.VoucherDate, ct) ||
            await periodService.IsDateLockedAsync(request.VoucherDate, ct))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Không thể sửa phiếu dịch vụ thuộc kỳ kế toán đã khóa.");
        }

        if (existing.Lines.Any(l => l.LineStatus == ServiceLineStatuses.Delivered))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Không thể sửa phiếu dịch vụ đã có hạng mục bàn giao.");
        }

        var payments = await paymentRepository.GetByServiceVoucherIdAsync(existing.VoucherId, ct);
        if (payments.Any(p => !p.IsCancelled && p.PaymentKind != PaymentKinds.Prepayment))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Không thể sửa phiếu dịch vụ đã phát sinh thu bổ sung.");
        }

        var validation = await BuildAndValidateLinesAsync(
            request.CustomerName,
            request.CustomerPhone,
            request.PaymentMethod,
            request.VoucherDate,
            existing.MinPrepayPercent,
            request.Lines,
            ct);

        if (!validation.Ok || validation.Data is null)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(validation.Message);
        }

        existing.VoucherDate = request.VoucherDate;
        existing.CustomerName = request.CustomerName.Trim();
        existing.CustomerPhone = validation.Data.NormalizedPhone;
        existing.Lines = validation.Data.Lines;
        existing.ProgressStatus = ServiceProgressStatuses.InProgress;

        await orderRepository.UpdateAsync(existing, ct);

        var prepayRecord = payments.FirstOrDefault(p => !p.IsCancelled && p.PaymentKind == PaymentKinds.Prepayment);
        if (prepayRecord is not null)
        {
            // Trả trước về 0 (khi quy định cho phép 0%) thì hủy phiếu thu cũ thay vì lưu phiếu thu 0 đồng.
            prepayRecord.IsCancelled = existing.TotalPrepaid <= 0m;
            prepayRecord.PaymentDate = existing.VoucherDate;
            prepayRecord.Amount = prepayRecord.IsCancelled ? prepayRecord.Amount : existing.TotalPrepaid;
            prepayRecord.PaymentMethod = PaymentMethods.Normalize(request.PaymentMethod);
            await paymentRepository.UpdateAsync(prepayRecord, ct);
        }
        else if (existing.TotalPrepaid > 0m)
        {
            await AddPrepaymentAsync(actor, existing, request.PaymentMethod, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);

        return ServiceOperationResult<ServiceOrderDto>.Success(
            existing,
            $"Đã cập nhật phiếu dịch vụ {existing.VoucherId}.",
            existing.VoucherId);
    }

    public async Task<ServiceOperationResult> CancelAsync(
        ActorContext actor,
        string voucherId,
        string reason,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.ServiceCreate))
        {
            return ServiceOperationResult.Fail("Bạn không có quyền hủy phiếu dịch vụ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return ServiceOperationResult.Fail("Hủy phiếu dịch vụ bắt buộc phải nhập lý do.");
        }

        var order = await orderRepository.GetByIdAsync(voucherId, ct);
        if (order is null)
        {
            return ServiceOperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
        }

        if (order.ApprovalStatus is VoucherApprovalStatuses.Cancelled or VoucherApprovalStatuses.Rejected)
        {
            return ServiceOperationResult.Fail("Phiếu dịch vụ này đã bị hủy hoặc từ chối trước đó.");
        }

        if (order.ProgressStatus == ServiceProgressStatuses.Completed)
        {
            return ServiceOperationResult.Fail("Không thể hủy phiếu dịch vụ đã hoàn thành bàn giao.");
        }

        if (await periodService.IsDateLockedAsync(order.VoucherDate, ct) ||
            await HasPaymentInLockedPeriodAsync(order.VoucherId, ct))
        {
            return ServiceOperationResult.Fail(
                "Không thể hủy phiếu dịch vụ có ngày lập hoặc phiếu thu thuộc kỳ kế toán đã khóa.");
        }

        order.ApprovalStatus = VoucherApprovalStatuses.Cancelled;
        order.NoteReason = reason.Trim();
        await orderRepository.UpdateAsync(order, ct);

        await CancelLinkedPaymentsAsync(order.VoucherId, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult.Success($"Đã hủy phiếu dịch vụ {order.VoucherId}.", order.VoucherId);
    }

    public async Task<ServiceOperationResult> ApproveAsync(
        ActorContext actor,
        string voucherId,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.VoucherApprove))
        {
            return ServiceOperationResult.Fail("Bạn không có quyền duyệt phiếu dịch vụ.");
        }

        var order = await orderRepository.GetByIdAsync(voucherId, ct);
        if (order is null)
        {
            return ServiceOperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
        }

        if (order.ApprovalStatus != VoucherApprovalStatuses.Pending)
        {
            return ServiceOperationResult.Fail("Chỉ có thể duyệt phiếu dịch vụ đang ở trạng thái 'Chờ duyệt'.");
        }

        if (string.Equals(order.CreatorId, actor.EmployeeId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceOperationResult.Fail("Người duyệt phiếu phải khác người lập phiếu.");
        }

        if (await periodService.IsDateLockedAsync(order.VoucherDate, ct))
        {
            return ServiceOperationResult.Fail("Không thể duyệt phiếu thuộc kỳ kế toán đã khóa.");
        }

        order.ApprovalStatus = VoucherApprovalStatuses.Approved;
        order.ApproverId = actor.EmployeeId;
        order.ApproverName = actor.FullName;
        order.ApprovedAt = DateTime.Now;
        order.NoteReason = null;

        await orderRepository.UpdateAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult.Success($"Đã duyệt phiếu dịch vụ {order.VoucherId}.", order.VoucherId);
    }

    public async Task<ServiceOperationResult> RejectAsync(
        ActorContext actor,
        string voucherId,
        string reason,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.VoucherApprove))
        {
            return ServiceOperationResult.Fail("Bạn không có quyền từ chối phiếu dịch vụ.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return ServiceOperationResult.Fail("Từ chối phiếu dịch vụ bắt buộc phải nhập lý do.");
        }

        var order = await orderRepository.GetByIdAsync(voucherId, ct);
        if (order is null)
        {
            return ServiceOperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
        }

        if (order.ApprovalStatus != VoucherApprovalStatuses.Pending)
        {
            return ServiceOperationResult.Fail("Chỉ có thể từ chối phiếu dịch vụ đang ở trạng thái 'Chờ duyệt'.");
        }

        if (string.Equals(order.CreatorId, actor.EmployeeId, StringComparison.OrdinalIgnoreCase))
        {
            return ServiceOperationResult.Fail("Người từ chối phiếu phải khác người lập phiếu.");
        }

        if (await periodService.IsDateLockedAsync(order.VoucherDate, ct) ||
            await HasPaymentInLockedPeriodAsync(order.VoucherId, ct))
        {
            return ServiceOperationResult.Fail(
                "Không thể từ chối phiếu có ngày lập hoặc phiếu thu thuộc kỳ kế toán đã khóa.");
        }

        order.ApprovalStatus = VoucherApprovalStatuses.Rejected;
        order.ApproverId = actor.EmployeeId;
        order.ApproverName = actor.FullName;
        order.ApprovedAt = DateTime.Now;
        order.NoteReason = reason.Trim();

        await orderRepository.UpdateAsync(order, ct);
        await CancelLinkedPaymentsAsync(order.VoucherId, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return ServiceOperationResult.Success($"Đã từ chối phiếu dịch vụ {order.VoucherId}.", order.VoucherId);
    }

    public async Task<ServiceOperationResult<ServiceOrderDto>> DeliverLineAsync(
        ActorContext actor,
        DeliverServiceLineRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.ServiceCreate))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail("Bạn không có quyền cập nhật bàn giao dịch vụ.");
        }

        if (await periodService.IsDateLockedAsync(request.ActionDate, ct))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                $"Kỳ kế toán {request.ActionDate.Month:D2}/{request.ActionDate.Year} đã khóa.");
        }

        var order = await orderRepository.GetByIdAsync(request.VoucherId, ct);
        if (order is null)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail("Không tìm thấy phiếu dịch vụ.");
        }

        if (order.ApprovalStatus != VoucherApprovalStatuses.Approved)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Chỉ được bàn giao hạng mục của phiếu dịch vụ ở trạng thái 'Đã duyệt'.");
        }

        var line = order.Lines.FirstOrDefault(l => l.LineId == request.LineId);
        if (line is null)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail("Không tìm thấy dòng dịch vụ cần bàn giao.");
        }

        if (line.LineStatus == ServiceLineStatuses.Delivered)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail("Dòng dịch vụ này đã được bàn giao trước đó.");
        }

        line.LineStatus = ServiceLineStatuses.Delivered;
        line.DeliveredAt = DateTime.Now;
        line.StatusRevertReason = null;

        order.ProgressStatus = order.Lines.All(l => l.LineStatus == ServiceLineStatuses.Delivered)
            ? ServiceProgressStatuses.Completed
            : ServiceProgressStatuses.InProgress;

        await orderRepository.UpdateAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult<ServiceOrderDto>.Success(
            order,
            $"Đã bàn giao hạng mục '{line.ServiceTypeName}'.",
            order.VoucherId);
    }

    public async Task<ServiceOperationResult<ServiceOrderDto>> RevertLineStatusAsync(
        ActorContext actor,
        RevertServiceLineRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.VoucherApprove))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Chỉ người có quyền quản lý mới được chuyển ngược trạng thái từ 'Đã giao' về 'Chưa giao'.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Chuyển ngược trạng thái từ 'Đã giao' về 'Chưa giao' bắt buộc phải có lý do.");
        }

        if (await periodService.IsDateLockedAsync(request.ActionDate, ct))
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                $"Kỳ kế toán {request.ActionDate.Month:D2}/{request.ActionDate.Year} đã khóa.");
        }

        var order = await orderRepository.GetByIdAsync(request.VoucherId, ct);
        if (order is null)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail("Không tìm thấy phiếu dịch vụ.");
        }

        if (order.ApprovalStatus != VoucherApprovalStatuses.Approved)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Chỉ được chuyển ngược hạng mục của phiếu dịch vụ ở trạng thái 'Đã duyệt'.");
        }

        var line = order.Lines.FirstOrDefault(l => l.LineId == request.LineId);
        if (line is null)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail("Không tìm thấy dòng dịch vụ.");
        }

        if (line.LineStatus != ServiceLineStatuses.Delivered)
        {
            return ServiceOperationResult<ServiceOrderDto>.Fail(
                "Dòng dịch vụ hiện chưa ở trạng thái 'Đã giao'.");
        }

        line.LineStatus = ServiceLineStatuses.NotDelivered;
        line.DeliveredAt = null;
        line.StatusRevertReason = request.Reason.Trim();
        order.ProgressStatus = ServiceProgressStatuses.InProgress;

        await orderRepository.UpdateAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult<ServiceOrderDto>.Success(
            order,
            $"Đã chuyển ngược hạng mục '{line.ServiceTypeName}' về 'Chưa giao'.",
            order.VoucherId);
    }

    private async Task AddPrepaymentAsync(
        ActorContext actor,
        ServiceOrderDto order,
        string paymentMethod,
        CancellationToken ct)
    {
        var paymentId = await paymentRepository.GenerateNextPaymentIdAsync(ct);
        await paymentRepository.AddAsync(new ServicePaymentDto
        {
            PaymentId = paymentId,
            ServiceVoucherId = order.VoucherId,
            ServiceLineId = null,
            PaymentDate = order.VoucherDate,
            Amount = order.TotalPrepaid,
            PaymentKind = PaymentKinds.Prepayment,
            PaymentMethod = PaymentMethods.Normalize(paymentMethod),
            CollectorId = actor.EmployeeId,
            CollectorName = actor.FullName,
            Note = "Thu trả trước khi lập phiếu dịch vụ."
        }, ct);
    }

    // Hủy/từ chối sẽ loại phiếu thu khỏi doanh thu: không được làm thay đổi số liệu của kỳ đã khóa.
    private async Task<bool> HasPaymentInLockedPeriodAsync(string voucherId, CancellationToken ct)
    {
        var payments = await paymentRepository.GetByServiceVoucherIdAsync(voucherId, ct);
        foreach (var payment in payments.Where(p => !p.IsCancelled))
        {
            if (await periodService.IsDateLockedAsync(payment.PaymentDate, ct))
            {
                return true;
            }
        }

        return false;
    }

    private async Task CancelLinkedPaymentsAsync(string voucherId, CancellationToken ct)
    {
        var payments = await paymentRepository.GetByServiceVoucherIdAsync(voucherId, ct);
        foreach (var payment in payments.Where(p => !p.IsCancelled))
        {
            payment.IsCancelled = true;
            await paymentRepository.UpdateAsync(payment, ct);
        }
    }

    private async Task<ServiceOperationResult<ValidatedOrderPayload>> BuildAndValidateLinesAsync(
        string customerName,
        string customerPhone,
        string paymentMethod,
        DateOnly voucherDate,
        decimal minPrepayPercent,
        List<ServiceOrderLineRequest> requestedLines,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(customerName))
        {
            return ServiceOperationResult<ValidatedOrderPayload>.Fail("Tên khách hàng là bắt buộc.");
        }

        if (!PhoneNumberNormalizer.TryNormalize(customerPhone, out var normalizedPhone))
        {
            return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                "Số điện thoại khách hàng không hợp lệ (cần đúng định dạng SĐT Việt Nam 10 chữ số).");
        }

        if (!PaymentMethods.IsValid(paymentMethod))
        {
            return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                "Phương thức thanh toán phải là 'Tiền mặt' hoặc 'Chuyển khoản'.");
        }

        if (requestedLines is null || requestedLines.Count == 0)
        {
            return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                "Phiếu dịch vụ phải có ít nhất 1 hạng mục dịch vụ.");
        }

        var lines = new List<ServiceOrderLineDto>(requestedLines.Count);
        for (var i = 0; i < requestedLines.Count; i++)
        {
            var item = requestedLines[i];
            var lineNo = i + 1;

            var catalog = await catalogProvider.GetByIdAsync(item.ServiceTypeId, ct);
            if (catalog is null)
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo}: Không tìm thấy loại dịch vụ '{item.ServiceTypeId}'.");
            }

            if (!catalog.IsActive)
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo}: Loại dịch vụ '{catalog.ServiceTypeName}' đã ngừng hoạt động.");
            }

            if (item.ExtraCost < 0m)
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo}: Chi phí riêng không được âm.");
            }

            // Cột tiền là decimal(18,0): chặn số lẻ để SQL Server không tự làm tròn khác với số đã kiểm tra.
            if (item.ExtraCost != decimal.Truncate(item.ExtraCost) || item.PrepaidAmount != decimal.Truncate(item.PrepaidAmount))
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo}: Chi phí riêng và tiền trả trước phải là số nguyên VNĐ.");
            }

            if (item.Quantity <= 0)
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo}: Số lượng dịch vụ phải là số nguyên lớn hơn 0.");
            }

            if (item.DeliveryDate < voucherDate)
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo}: Ngày giao dự kiến không được nhỏ hơn ngày lập phiếu.");
            }

            var calculatedPrice = catalog.BaseUnitPrice + item.ExtraCost;
            var lineTotal = calculatedPrice * item.Quantity;
            var minRequiredPrepay = Math.Ceiling(lineTotal * minPrepayPercent / 100m);

            if (item.PrepaidAmount < minRequiredPrepay)
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo} ({catalog.ServiceTypeName}): Tiền trả trước tối thiểu là {minRequiredPrepay:N0} VNĐ ({minPrepayPercent:0.##}% của {lineTotal:N0} VNĐ).");
            }

            if (item.PrepaidAmount > lineTotal)
            {
                return ServiceOperationResult<ValidatedOrderPayload>.Fail(
                    $"Dòng {lineNo} ({catalog.ServiceTypeName}): Tiền trả trước ({item.PrepaidAmount:N0} VNĐ) không được vượt quá thành tiền ({lineTotal:N0} VNĐ).");
            }

            lines.Add(new ServiceOrderLineDto
            {
                LineId = lineNo,
                ServiceTypeId = catalog.ServiceTypeId,
                ServiceTypeName = catalog.ServiceTypeName,
                BaseUnitPrice = catalog.BaseUnitPrice,
                ExtraCost = item.ExtraCost,
                Quantity = item.Quantity,
                PrepaidAmount = item.PrepaidAmount,
                CollectedAmount = item.PrepaidAmount,
                DeliveryDate = item.DeliveryDate,
                LineStatus = ServiceLineStatuses.NotDelivered,
                Note = item.Note?.Trim()
            });
        }

        return ServiceOperationResult<ValidatedOrderPayload>.Success(
            new ValidatedOrderPayload(normalizedPhone, lines));
    }

    private sealed record ValidatedOrderPayload(string NormalizedPhone, List<ServiceOrderLineDto> Lines);
}
