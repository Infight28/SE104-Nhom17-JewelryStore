using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Contracts;

namespace JewelryStore.Web.Services.Implementations;

public sealed class AccountingPeriodService(
    IAccountingPeriodRepository periodRepository,
    IUnitOfWork unitOfWork) : IAccountingPeriodService
{
    public async Task<AccountingPeriodDto> GetPeriodAsync(int year, int month, CancellationToken ct = default)
    {
        var existing = await periodRepository.GetAsync(year, month, ct);
        return existing ?? new AccountingPeriodDto
        {
            Year = year,
            Month = month,
            Status = AccountingPeriodStatuses.Open
        };
    }

    public async Task<bool> IsDateLockedAsync(DateOnly date, CancellationToken ct = default)
    {
        var period = await periodRepository.GetAsync(date.Year, date.Month, ct);
        return period is not null &&
               string.Equals(period.Status, AccountingPeriodStatuses.Locked, StringComparison.Ordinal);
    }

    public async Task<ServiceOperationResult<AccountingPeriodDto>> ChangeStatusAsync(
        ActorContext actor,
        ChangePeriodStatusRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.PeriodClose))
        {
            return ServiceOperationResult<AccountingPeriodDto>.Fail(
                "Bạn không có quyền chốt, khóa hoặc mở lại kỳ kế toán.");
        }

        if (request.Year is < 2000 or > 2100 || request.Month is < 1 or > 12)
        {
            return ServiceOperationResult<AccountingPeriodDto>.Fail(
                "Tháng hoặc năm kế toán không hợp lệ.");
        }

        if (request.TargetStatus is not (AccountingPeriodStatuses.Open
            or AccountingPeriodStatuses.Closed
            or AccountingPeriodStatuses.Locked))
        {
            return ServiceOperationResult<AccountingPeriodDto>.Fail(
                "Trạng thái kỳ kế toán không hợp lệ (chỉ chấp nhận Mở, Đã chốt, Đã khóa).");
        }

        var current = await GetPeriodAsync(request.Year, request.Month, ct);
        if (string.Equals(current.Status, request.TargetStatus, StringComparison.Ordinal))
        {
            return ServiceOperationResult<AccountingPeriodDto>.Fail(
                $"Kỳ {request.Month:D2}/{request.Year} hiện đã ở trạng thái '{current.Status}'.");
        }

        // Luồng hợp lệ (mục 5 hợp đồng): Đã khóa chỉ được mở lại về Mở, không đi tắt sang Đã chốt để né lý do.
        if (current.Status == AccountingPeriodStatuses.Locked && request.TargetStatus != AccountingPeriodStatuses.Open)
        {
            return ServiceOperationResult<AccountingPeriodDto>.Fail(
                $"Kỳ {request.Month:D2}/{request.Year} đã khóa chỉ được mở lại về trạng thái '{AccountingPeriodStatuses.Open}'.");
        }

        if (current.Status == AccountingPeriodStatuses.Locked &&
            request.TargetStatus == AccountingPeriodStatuses.Open &&
            string.IsNullOrWhiteSpace(request.Reason))
        {
            return ServiceOperationResult<AccountingPeriodDto>.Fail(
                "Mở lại kỳ kế toán đã khóa bắt buộc phải ghi rõ lý do.");
        }

        var updated = new AccountingPeriodDto
        {
            Year = request.Year,
            Month = request.Month,
            Status = request.TargetStatus,
            UpdatedById = actor.EmployeeId,
            UpdatedByName = actor.FullName,
            UpdatedAt = DateTime.Now,
            Reason = request.Reason?.Trim()
        };

        await periodRepository.UpsertAsync(updated, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ServiceOperationResult<AccountingPeriodDto>.Success(
            updated,
            $"Đã chuyển kỳ {request.Month:D2}/{request.Year} sang trạng thái '{request.TargetStatus}'.",
            $"{request.Year}-{request.Month:D2}");
    }
}
