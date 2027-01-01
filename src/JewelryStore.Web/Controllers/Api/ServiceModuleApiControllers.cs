using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Api;

[Route("api/v1/service-types")]
public sealed class ServiceTypesApiController(IServiceCatalogService service) : SalesInventoryControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] ServiceTypeFilterRequest filter, CancellationToken ct) =>
        FromResult(await service.SearchAsync(filter, ct));

    [HttpGet("{code}")]
    public async Task<IActionResult> Get(string code, CancellationToken ct) =>
        FromResult(await service.GetByIdAsync(code, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateServiceTypeRequest request, CancellationToken ct) =>
        FromResult(await service.CreateAsync(request, ct), created: true);

    [HttpPut("{code}")]
    public async Task<IActionResult> Update(string code, [FromBody] UpdateServiceTypeRequest request, CancellationToken ct) =>
        FromResult(await service.UpdateAsync(code, request, ct));

    [HttpDelete("{code}")]
    public async Task<IActionResult> Delete(string code, CancellationToken ct) =>
        FromResult(await service.DeleteAsync(code, ct));
}

[Route("api/v1/service-settings")]
public sealed class ServiceSettingsApiController(IServiceCatalogService service) : SalesInventoryControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        FromResult(await service.GetSettingsAsync(ct));

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateServiceSettingsRequest request, CancellationToken ct) =>
        FromResult(await service.UpdateSettingsAsync(request, ct));
}

[Route("api/v1/service-orders")]
public sealed class ServiceOrdersApiController(IServiceOrderService orders, IServicePaymentService payments)
    : SalesInventoryControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] ServiceOrderFilterRequest filter, CancellationToken ct) =>
        FromResult(await orders.SearchAsync(filter, ct));

    [HttpGet("new-code")]
    public async Task<IActionResult> NewCode(CancellationToken ct) =>
        FromResult(await orders.GetNewCodeAsync(ct));

    [HttpGet("{voucherId}")]
    public async Task<IActionResult> Get(string voucherId, CancellationToken ct) =>
        FromResult(await orders.GetByIdAsync(voucherId, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateServiceOrderRequest request, CancellationToken ct) =>
        FromResult(await orders.CreateAsync(request, ct), created: true);

    [HttpPost("{voucherId}/lines/{lineId:long}/deliver")]
    public async Task<IActionResult> Deliver(string voucherId, long lineId, [FromBody] DeliverServiceLineRequest request, CancellationToken ct) =>
        FromResult(await orders.DeliverLineAsync(voucherId, lineId, request, ct));

    [HttpPost("{voucherId}/lines/{lineId:long}/revert")]
    public async Task<IActionResult> Revert(string voucherId, long lineId, [FromBody] RevertServiceLineRequest request, CancellationToken ct) =>
        FromResult(await orders.RevertLineStatusAsync(voucherId, lineId, request, ct));

    [HttpGet("{voucherId}/payments")]
    public async Task<IActionResult> Payments(string voucherId, CancellationToken ct) =>
        FromResult(await payments.GetByServiceVoucherIdAsync(voucherId, ct));

    [HttpPost("{voucherId}/payments")]
    public async Task<IActionResult> Collect(string voucherId, [FromBody] CollectServicePaymentRequest request, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(request.ServiceVoucherId) &&
            !string.Equals(request.ServiceVoucherId, voucherId, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { succeeded = false, message = "Mã phiếu dịch vụ trong nội dung không khớp đường dẫn." });
        request.ServiceVoucherId = voucherId;
        return FromResult(await payments.CollectPaymentAsync(request, ct), created: true);
    }
}

[Route("api/v1/service-payments")]
public sealed class ServicePaymentsApiController(IServicePaymentService payments) : SalesInventoryControllerBase
{
    [HttpGet("new-code")]
    public async Task<IActionResult> NewCode(CancellationToken ct) =>
        FromResult(await payments.GetNewCodeAsync(ct));
}

[Route("api/v1/stocktakes")]
public sealed class StocktakesApiController(IStocktakeService stocktakes) : SalesInventoryControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] StocktakeFilterRequest filter, CancellationToken ct) =>
        FromResult(await stocktakes.SearchAsync(filter, ct));

    [HttpGet("new-code")]
    public async Task<IActionResult> NewCode(CancellationToken ct) =>
        FromResult(await stocktakes.GetNewCodeAsync(ct));

    [HttpGet("{voucherId}")]
    public async Task<IActionResult> Get(string voucherId, CancellationToken ct) =>
        FromResult(await stocktakes.GetByIdAsync(voucherId, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStocktakeRequest request, CancellationToken ct) =>
        FromResult(await stocktakes.CreateAsync(request, ct), created: true);

    [HttpPut("{voucherId}")]
    public async Task<IActionResult> Update(string voucherId, [FromBody] UpdateStocktakeRequest request, CancellationToken ct) =>
        FromResult(await stocktakes.UpdateAsync(voucherId, request, ct));

    [HttpPost("{voucherId}/confirm")]
    public async Task<IActionResult> Confirm(string voucherId, CancellationToken ct) =>
        FromResult(await stocktakes.ConfirmAsync(voucherId, ct));

    [HttpPost("{voucherId}/reject")]
    public async Task<IActionResult> Reject(string voucherId, [FromBody] RejectStocktakeRequest request, CancellationToken ct) =>
        FromResult(await stocktakes.RejectAsync(voucherId, request, ct));
}

[Route("api/v1/accounting-periods")]
public sealed class AccountingPeriodsApiController(IAccountingPeriodService periods) : SalesInventoryControllerBase
{
    [HttpGet("{year:int}/{month:int}")]
    public async Task<IActionResult> Get(int year, int month, CancellationToken ct) =>
        FromResult(await periods.GetPeriodAsync(year, month, ct));

    [HttpPost("{year:int}/{month:int}/status")]
    public async Task<IActionResult> ChangeStatus(int year, int month, [FromBody] ChangePeriodStatusRequest request, CancellationToken ct)
    {
        if ((request.Year != 0 && request.Year != year) || (request.Month != 0 && request.Month != month))
            return BadRequest(new { succeeded = false, message = "Tháng/năm trong nội dung không khớp đường dẫn." });
        request.Year = year;
        request.Month = month;
        return FromResult(await periods.ChangeStatusAsync(request, ct));
    }
}

[Route("api/v1/reports/service-revenue")]
public sealed class ServiceRevenueReportApiController(IServiceRevenueReportService reports) : SalesInventoryControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] string? yearMonth, CancellationToken ct) =>
        FromResult(await reports.GetMonthlyReportAsync(yearMonth, ct));
}
