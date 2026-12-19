using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Api;

public sealed record ReasonRequest(string Reason);

/// <summary>
/// Quyền luôn kiểm tra lại trong Service; controller chỉ xác định người dùng hiện tại.
/// Lỗi nghiệp vụ trả 400 kèm { ok, message }; chưa đăng nhập trả 401.
/// </summary>
[ApiController]
public abstract class ServiceModuleApiControllerBase(ICurrentUserAccessor currentUser) : ControllerBase
{
    // shortcut: quyền của module suy từ cờ quyền hiện có của ICurrentUserAccessor theo ROLE_MATRIX
    // (lập phiếu bán -> dịch vụ/thu tiền, lập phiếu mua -> kiểm kê, xem báo cáo -> khóa kỳ);
    // đổi sang claim perm:* riêng khi nhánh Auth định nghĩa đủ quyền service_create/stocktake_create/period_close.
    protected ActorContext? CurrentActor()
    {
        var user = currentUser.GetCurrentUser();
        if (!user.IsAuthenticated)
        {
            return null;
        }

        var permissions = new HashSet<string>();
        if (user.EffectiveCanCreateSale) permissions.Add(BackendPermissionKeys.ServiceCreate);
        if (user.EffectiveCanCreatePurchase) permissions.Add(BackendPermissionKeys.StocktakeCreate);
        if (user.EffectiveCanApproveVouchers) permissions.Add(BackendPermissionKeys.VoucherApprove);
        if (user.EffectiveCanViewReports)
        {
            permissions.Add(BackendPermissionKeys.ReportView);
            permissions.Add(BackendPermissionKeys.PeriodClose);
        }

        var role = user.Role switch
        {
            UserRole.Manager => BackendRoles.Manager,
            UserRole.WarehouseStaff => BackendRoles.WarehouseStaff,
            _ => BackendRoles.SalesStaff
        };
        return new ActorContext(user.UserId, user.FullName, role, permissions);
    }

    protected IActionResult NotSignedIn() =>
        Unauthorized(new { ok = false, message = "Vui lòng đăng nhập." });

    protected IActionResult FromResult(ServiceOperationResult result) =>
        result.Ok ? Ok(result) : BadRequest(result);

    protected IActionResult FromResult<T>(ServiceOperationResult<T> result) =>
        result.Ok ? Ok(result) : BadRequest(result);

    protected static DateOnly OrToday(DateOnly date) =>
        date == default ? ValidationHelpers.TodayVietnamDate() : date;
}

[Route("api/v1/service-orders")]
public sealed class ServiceOrdersApiController(
    ICurrentUserAccessor currentUser,
    IServiceOrderService orders,
    IServicePaymentService payments) : ServiceModuleApiControllerBase(currentUser)
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] ServiceOrderFilterRequest filter, CancellationToken ct) =>
        CurrentActor() is null ? NotSignedIn() : Ok(await orders.SearchAsync(filter, ct));

    [HttpGet("{voucherId}")]
    public async Task<IActionResult> Get(string voucherId, CancellationToken ct) =>
        CurrentActor() is null ? NotSignedIn()
        : await orders.GetByIdAsync(voucherId, ct) is { } order ? Ok(order) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Create(CreateServiceOrderRequest request, CancellationToken ct) =>
        CurrentActor() is { } actor ? FromResult(await orders.CreateAsync(actor, request, ct)) : NotSignedIn();

    [HttpPut("{voucherId}")]
    public async Task<IActionResult> Update(string voucherId, UpdateServiceOrderRequest request, CancellationToken ct)
    {
        request.VoucherId = voucherId;
        return CurrentActor() is { } actor ? FromResult(await orders.UpdateAsync(actor, request, ct)) : NotSignedIn();
    }

    [HttpPost("{voucherId}/cancel")]
    public async Task<IActionResult> Cancel(string voucherId, ReasonRequest body, CancellationToken ct) =>
        CurrentActor() is { } actor ? FromResult(await orders.CancelAsync(actor, voucherId, body.Reason, ct)) : NotSignedIn();

    [HttpPost("{voucherId}/approve")]
    public async Task<IActionResult> Approve(string voucherId, CancellationToken ct) =>
        CurrentActor() is { } actor ? FromResult(await orders.ApproveAsync(actor, voucherId, ct)) : NotSignedIn();

    [HttpPost("{voucherId}/reject")]
    public async Task<IActionResult> Reject(string voucherId, ReasonRequest body, CancellationToken ct) =>
        CurrentActor() is { } actor ? FromResult(await orders.RejectAsync(actor, voucherId, body.Reason, ct)) : NotSignedIn();

    [HttpPost("{voucherId}/lines/{lineId:int}/deliver")]
    public async Task<IActionResult> Deliver(string voucherId, int lineId, DeliverServiceLineRequest request, CancellationToken ct)
    {
        request.VoucherId = voucherId;
        request.LineId = lineId;
        request.ActionDate = OrToday(request.ActionDate);
        return CurrentActor() is { } actor ? FromResult(await orders.DeliverLineAsync(actor, request, ct)) : NotSignedIn();
    }

    [HttpPost("{voucherId}/lines/{lineId:int}/revert")]
    public async Task<IActionResult> Revert(string voucherId, int lineId, RevertServiceLineRequest request, CancellationToken ct)
    {
        request.VoucherId = voucherId;
        request.LineId = lineId;
        request.ActionDate = OrToday(request.ActionDate);
        return CurrentActor() is { } actor ? FromResult(await orders.RevertLineStatusAsync(actor, request, ct)) : NotSignedIn();
    }

    [HttpGet("{voucherId}/payments")]
    public async Task<IActionResult> Payments(string voucherId, CancellationToken ct) =>
        CurrentActor() is null ? NotSignedIn() : Ok(await payments.GetByServiceVoucherIdAsync(voucherId, ct));

    [HttpPost("{voucherId}/payments")]
    public async Task<IActionResult> Collect(string voucherId, CollectServicePaymentRequest request, CancellationToken ct)
    {
        request.ServiceVoucherId = voucherId;
        request.PaymentDate = OrToday(request.PaymentDate);
        return CurrentActor() is { } actor ? FromResult(await payments.CollectPaymentAsync(actor, request, ct)) : NotSignedIn();
    }
}

[Route("api/v1/stocktakes")]
public sealed class StocktakesApiController(
    ICurrentUserAccessor currentUser,
    IStocktakeService stocktakes) : ServiceModuleApiControllerBase(currentUser)
{
    [HttpGet("stock-as-of")]
    public async Task<IActionResult> StockAsOf([FromQuery] DateOnly date, CancellationToken ct) =>
        CurrentActor() is null ? NotSignedIn() : Ok(await stocktakes.GetStockAsOfDateAsync(OrToday(date), ct));

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] StocktakeFilterRequest filter, CancellationToken ct) =>
        CurrentActor() is null ? NotSignedIn() : Ok(await stocktakes.SearchAsync(filter, ct));

    [HttpGet("{voucherId}")]
    public async Task<IActionResult> Get(string voucherId, CancellationToken ct) =>
        CurrentActor() is null ? NotSignedIn()
        : await stocktakes.GetByIdAsync(voucherId, ct) is { } stocktake ? Ok(stocktake) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Create(CreateStocktakeRequest request, CancellationToken ct) =>
        CurrentActor() is { } actor ? FromResult(await stocktakes.CreateAsync(actor, request, ct)) : NotSignedIn();

    [HttpPost("{voucherId}/approve")]
    public async Task<IActionResult> Approve(string voucherId, CancellationToken ct) =>
        CurrentActor() is { } actor ? FromResult(await stocktakes.ApproveAsync(actor, voucherId, ct)) : NotSignedIn();

    [HttpPost("{voucherId}/reject")]
    public async Task<IActionResult> Reject(string voucherId, ReasonRequest body, CancellationToken ct) =>
        CurrentActor() is { } actor ? FromResult(await stocktakes.RejectAsync(actor, voucherId, body.Reason, ct)) : NotSignedIn();
}

[Route("api/v1/accounting-periods")]
public sealed class AccountingPeriodsApiController(
    ICurrentUserAccessor currentUser,
    IAccountingPeriodService periods) : ServiceModuleApiControllerBase(currentUser)
{
    [HttpGet("{year:int}/{month:int}")]
    public async Task<IActionResult> Get(int year, int month, CancellationToken ct) =>
        CurrentActor() is null ? NotSignedIn() : Ok(await periods.GetPeriodAsync(year, month, ct));

    [HttpPost("{year:int}/{month:int}/status")]
    public async Task<IActionResult> ChangeStatus(int year, int month, ChangePeriodStatusRequest request, CancellationToken ct)
    {
        request.Year = year;
        request.Month = month;
        return CurrentActor() is { } actor ? FromResult(await periods.ChangeStatusAsync(actor, request, ct)) : NotSignedIn();
    }
}

[Route("api/v1/reports/service-revenue")]
public sealed class ServiceRevenueReportApiController(
    ICurrentUserAccessor currentUser,
    IServiceRevenueReportService reports) : ServiceModuleApiControllerBase(currentUser)
{
    /// <summary>?year=2026&amp;month=12 (BM14) hoặc ?fromDate=2026-12-01&amp;toDate=2026-12-31; mặc định tháng hiện tại.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? year, [FromQuery] int? month,
        [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate,
        CancellationToken ct)
    {
        if (CurrentActor() is not { } actor)
        {
            return NotSignedIn();
        }

        ServiceRevenueReportRequest request;
        if (fromDate is { } from && toDate is { } to)
        {
            request = new ServiceRevenueReportRequest { FromDate = from, ToDate = to };
        }
        else
        {
            var today = ValidationHelpers.TodayVietnamDate();
            var (y, m) = (year ?? today.Year, month ?? today.Month);
            if (y is < 2000 or > 2100 || m is < 1 or > 12)
            {
                return BadRequest(ServiceOperationResult.Fail("Tháng hoặc năm báo cáo không hợp lệ."));
            }

            request = ServiceRevenueReportRequest.ForMonth(y, m);
        }

        return FromResult(await reports.GetReportAsync(actor, request, ct));
    }
}
