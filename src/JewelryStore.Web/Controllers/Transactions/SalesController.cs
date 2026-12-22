using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Services.Sales;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Transactions;

[Route("api/v1/sales")]
public sealed class SalesController(ISaleService service) : SalesInventoryControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SaleFilterRequest filter, CancellationToken cancellationToken) =>
        FromResult(await service.SearchAsync(filter, cancellationToken));

    [HttpGet("new-code")]
    public async Task<IActionResult> NewCode(CancellationToken cancellationToken) =>
        FromResult(await service.GetNewCodeAsync(cancellationToken));

    [HttpGet("{voucherCode}")]
    public async Task<IActionResult> GetById(string voucherCode, CancellationToken cancellationToken) =>
        FromResult(await service.GetByIdAsync(voucherCode, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSaleReceiptRequest request, CancellationToken cancellationToken) =>
        FromResult(await service.CreateAsync(request, cancellationToken), created: true);
}
