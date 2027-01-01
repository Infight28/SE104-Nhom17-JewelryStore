using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Services.Purchases;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Transactions;

[Route("api/v1/purchases")]
public sealed class PurchasesController : SalesInventoryControllerBase
{
    private readonly IPurchaseService _service;

    public PurchasesController(IPurchaseService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] PurchaseFilterRequest filter, CancellationToken cancellationToken)
    {
        // Lọc theo tổng tiền cũng làm lộ giá mua nên không áp dụng với nhân viên bán hàng.
        if (User.HidesCost()) filter.MinTotal = null;
        return FromResult(await _service.SearchAsync(filter, cancellationToken),
            items => items.Select(x => SalesStaffViews.WithoutCost(x)));
    }

    [HttpGet("new-code")]
    public async Task<IActionResult> NewCode(CancellationToken cancellationToken) =>
        FromResult(await _service.GetNewCodeAsync(cancellationToken));

    [HttpGet("{code}")]
    public async Task<IActionResult> Get(string code, CancellationToken cancellationToken) =>
        FromResult(await _service.GetByIdAsync(code, cancellationToken), x => SalesStaffViews.WithoutCost(x));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseReceiptRequest request, CancellationToken cancellationToken) =>
        FromResult(await _service.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{code}")]
    public async Task<IActionResult> Update(string code, [FromBody] UpdatePurchaseReceiptRequest request, CancellationToken cancellationToken) =>
        FromResult(await _service.UpdateAsync(code, request, cancellationToken));

    [HttpPost("{code}/approve")]
    public async Task<IActionResult> Approve(string code, CancellationToken cancellationToken) =>
        FromResult(await _service.ApproveAsync(code, cancellationToken));

    [HttpPost("{code}/reject")]
    public async Task<IActionResult> Reject(string code, [FromBody] RejectPurchaseRequest request, CancellationToken cancellationToken) =>
        FromResult(await _service.RejectAsync(code, request, cancellationToken));
}
