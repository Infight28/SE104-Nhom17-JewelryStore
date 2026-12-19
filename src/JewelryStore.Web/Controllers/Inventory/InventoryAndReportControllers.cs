using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using JewelryStore.Web.Services.Reports;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Inventory;

[Route("api/v1/inventory")]
public sealed class InventoryController : SalesInventoryControllerBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IClock _clock;

    public InventoryController(IInventoryService inventoryService, IClock clock)
    {
        _inventoryService = inventoryService;
        _clock = clock;
    }

    [HttpGet("stock")]
    public async Task<IActionResult> SearchStock([FromQuery] StockFilterRequest filter, CancellationToken cancellationToken)
    {
        var items = await _inventoryService.SearchStockAsync(filter, cancellationToken);
        return Ok(new { succeeded = true, data = items });
    }

    [HttpGet("as-of")]
    public async Task<IActionResult> GetStockAsOfDate(
        [FromQuery] DateOnly? date,
        [FromQuery] int? productId,
        CancellationToken cancellationToken)
    {
        var targetDate = date ?? _clock.Today;
        var items = await _inventoryService.GetStockAsOfDateAsync(targetDate, productId, cancellationToken);
        return Ok(new { succeeded = true, data = items });
    }

    [HttpGet("ledger")]
    public async Task<IActionResult> GetLedger([FromQuery] StockLedgerFilterRequest filter, CancellationToken cancellationToken)
    {
        var entries = await _inventoryService.GetLedgerAsync(filter, cancellationToken);
        return Ok(new { succeeded = true, data = entries });
    }
}

[Route("api/v1/reports")]
public sealed class SalesInventoryReportsController : SalesInventoryControllerBase
{
    private readonly ISalesInventoryReportService _reportService;

    public SalesInventoryReportsController(ISalesInventoryReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> GetMonthlyInventory([FromQuery] string? yearMonth, CancellationToken cancellationToken) =>
        FromResult(await _reportService.GetMonthlyInventoryReportAsync(yearMonth, cancellationToken));

    [HttpGet("sales-revenue")]
    public async Task<IActionResult> GetMonthlySalesRevenue([FromQuery] string? yearMonth, CancellationToken cancellationToken) =>
        FromResult(await _reportService.GetMonthlySalesRevenueReportAsync(yearMonth, cancellationToken));

    [HttpGet("purchases")]
    public async Task<IActionResult> GetMonthlyPurchases([FromQuery] string? yearMonth, CancellationToken cancellationToken) =>
        FromResult(await _reportService.GetMonthlyPurchaseReportAsync(yearMonth, cancellationToken));
}
