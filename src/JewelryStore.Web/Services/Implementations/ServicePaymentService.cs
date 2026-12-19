using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Contracts;

namespace JewelryStore.Web.Services.Implementations;

public sealed class ServicePaymentService(
    IServiceOrderRepository orderRepository,
    IServicePaymentRepository paymentRepository,
    IAccountingPeriodService periodService,
    IUnitOfWork unitOfWork) : IServicePaymentService
{
    public Task<IReadOnlyList<ServicePaymentDto>> GetByServiceVoucherIdAsync(
        string serviceVoucherId,
        CancellationToken ct = default) =>
        paymentRepository.GetByServiceVoucherIdAsync(serviceVoucherId, ct);

    public async Task<ServiceOperationResult<ServicePaymentDto>> CollectPaymentAsync(
        ActorContext actor,
        CollectServicePaymentRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.ServiceCreate))
        {
            return ServiceOperationResult<ServicePaymentDto>.Fail(
                "Bạn không có quyền thu tiền dịch vụ (chỉ Nhân viên bán hàng được cấp quyền).");
        }

        if (request.Amount <= 0m || request.Amount != decimal.Truncate(request.Amount))
        {
            return ServiceOperationResult<ServicePaymentDto>.Fail(
                "Số tiền thu phải là số nguyên VNĐ lớn hơn 0.");
        }

        if (!PaymentMethods.IsValid(request.PaymentMethod))
        {
            return ServiceOperationResult<ServicePaymentDto>.Fail(
                "Phương thức thanh toán phải là 'Tiền mặt' hoặc 'Chuyển khoản'.");
        }

        if (await periodService.IsDateLockedAsync(request.PaymentDate, ct))
        {
            return ServiceOperationResult<ServicePaymentDto>.Fail(
                $"Kỳ kế toán {request.PaymentDate.Month:D2}/{request.PaymentDate.Year} đã khóa, không thể ghi nhận phiếu thu.");
        }

        var order = await orderRepository.GetByIdAsync(request.ServiceVoucherId, ct);
        if (order is null)
        {
            return ServiceOperationResult<ServicePaymentDto>.Fail("Không tìm thấy phiếu dịch vụ.");
        }

        if (order.ApprovalStatus is VoucherApprovalStatuses.Cancelled or VoucherApprovalStatuses.Rejected)
        {
            return ServiceOperationResult<ServicePaymentDto>.Fail(
                $"Không thể thu tiền cho phiếu dịch vụ ở trạng thái '{order.ApprovalStatus}'.");
        }

        if (request.PaymentDate < order.VoucherDate)
        {
            return ServiceOperationResult<ServicePaymentDto>.Fail(
                "Ngày thu tiền không được nhỏ hơn ngày lập phiếu dịch vụ.");
        }

        string paymentKind;
        if (request.ServiceLineId.HasValue)
        {
            var line = order.Lines.FirstOrDefault(l => l.LineId == request.ServiceLineId.Value);
            if (line is null)
            {
                return ServiceOperationResult<ServicePaymentDto>.Fail("Không tìm thấy dòng dịch vụ cần thu tiền.");
            }

            if (line.RemainingAmount <= 0m)
            {
                return ServiceOperationResult<ServicePaymentDto>.Fail(
                    $"Hạng mục '{line.ServiceTypeName}' đã thanh toán đủ.");
            }

            if (request.Amount > line.RemainingAmount)
            {
                return ServiceOperationResult<ServicePaymentDto>.Fail(
                    $"Số tiền thu ({request.Amount:N0} VNĐ) vượt quá số tiền còn lại của hạng mục ({line.RemainingAmount:N0} VNĐ).");
            }

            paymentKind = request.Amount == line.RemainingAmount
                ? PaymentKinds.Remaining
                : PaymentKinds.Additional;

            line.CollectedAmount += request.Amount;
        }
        else
        {
            if (order.TotalRemaining <= 0m)
            {
                return ServiceOperationResult<ServicePaymentDto>.Fail("Phiếu dịch vụ đã thanh toán đủ.");
            }

            if (request.Amount > order.TotalRemaining)
            {
                return ServiceOperationResult<ServicePaymentDto>.Fail(
                    $"Số tiền thu ({request.Amount:N0} VNĐ) vượt quá tổng tiền còn lại của phiếu ({order.TotalRemaining:N0} VNĐ).");
            }

            paymentKind = request.Amount == order.TotalRemaining
                ? PaymentKinds.Remaining
                : PaymentKinds.Additional;

            var remainingToAllocate = request.Amount;
            foreach (var line in order.Lines.Where(l => l.RemainingAmount > 0m))
            {
                if (remainingToAllocate <= 0m)
                {
                    break;
                }

                var applied = Math.Min(line.RemainingAmount, remainingToAllocate);
                line.CollectedAmount += applied;
                remainingToAllocate -= applied;
            }
        }

        var paymentId = await paymentRepository.GenerateNextPaymentIdAsync(ct);
        var payment = new ServicePaymentDto
        {
            PaymentId = paymentId,
            ServiceVoucherId = order.VoucherId,
            ServiceLineId = request.ServiceLineId,
            PaymentDate = request.PaymentDate,
            Amount = request.Amount,
            PaymentKind = paymentKind,
            PaymentMethod = PaymentMethods.Normalize(request.PaymentMethod),
            CollectorId = actor.EmployeeId,
            CollectorName = actor.FullName,
            Note = request.Note?.Trim(),
            IsCancelled = false
        };

        await paymentRepository.AddAsync(payment, ct);
        await orderRepository.UpdateAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return ServiceOperationResult<ServicePaymentDto>.Success(
            payment,
            $"Đã lập phiếu thu {payment.PaymentId} ({payment.PaymentKind}: {payment.Amount:N0} VNĐ).",
            payment.PaymentId);
    }
}
