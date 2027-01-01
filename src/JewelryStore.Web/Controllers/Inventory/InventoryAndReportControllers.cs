using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using JewelryStore.Web.Services.Reports;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Inventory;

[Route("api/v1/inventory")]
public sealed class InventoryController(IInventoryService service, IClock clock) : SalesInventoryControllerBase
{
    [HttpGet("stock")]
    public async Task<IActionResult> SearchStock([FromQuery] StockFilterRequest filter, CancellationToken cancellationToken)
    {
        var items = await service.SearchStockAsync(filter, cancellationToken);
        return User.HidesCost()
            ? Ok(new { succeeded = true, data = items.Select(x => SalesStaffViews.WithoutCost(x)) })
            : Ok(new { succeeded = true, data = items });
    }

    [HttpGet("as-of")]
    public async Task<IActionResult> GetStockAsOfDate([FromQuery] DateOnly? date, [FromQuery] string? productCode, CancellationToken cancellationToken) =>
        FromResult(await service.GetStockAsOfDateAsync(date ?? clock.Today, productCode, cancellationToken));
}

[Route("api/v1/reports")]
public sealed class SalesInventoryReportsController(ISalesInventoryReportService service) : SalesInventoryControllerBase
{
    [HttpGet("inventory")]
    public async Task<IActionResult> GetMonthlyInventory([FromQuery] string? yearMonth, CancellationToken cancellationToken) =>
        FromResult(await service.GetMonthlyInventoryReportAsync(yearMonth, cancellationToken));

    [HttpGet("sales-revenue")]
    public async Task<IActionResult> GetMonthlySalesRevenue([FromQuery] string? yearMonth, CancellationToken cancellationToken) =>
        FromResult(await service.GetMonthlySalesRevenueReportAsync(yearMonth, cancellationToken));

    [HttpGet("purchases")]
    public async Task<IActionResult> GetMonthlyPurchases([FromQuery] string? yearMonth, CancellationToken cancellationToken) =>
        FromResult(await service.GetMonthlyPurchaseReportAsync(yearMonth, cancellationToken));
}
