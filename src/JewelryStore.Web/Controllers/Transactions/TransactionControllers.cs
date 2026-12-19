using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Approvals;
using JewelryStore.Web.Services.Purchases;
using JewelryStore.Web.Services.Sales;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Transactions;

[Route("api/v1/purchases")]
public sealed class PurchasesController : SalesInventoryControllerBase
{
    private readonly IPurchaseService _purchaseService;

    public PurchasesController(IPurchaseService purchaseService)
    {
        _purchaseService = purchaseService;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] PurchaseFilterRequest filter, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.SearchAsync(filter, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseReceiptRequest request, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePurchaseReceiptRequest request, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/submit")]
    public async Task<IActionResult> Submit(int id, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.SubmitForApprovalAsync(id, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, [FromBody] CancelVoucherRequest request, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.CancelAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.ApproveAsync(id, cancellationToken));

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectVoucherRequest request, CancellationToken cancellationToken) =>
        FromResult(await _purchaseService.RejectAsync(id, request, cancellationToken));
}

[Route("api/v1/sales")]
public sealed class SalesController : SalesInventoryControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SaleFilterRequest filter, CancellationToken cancellationToken) =>
        FromResult(await _saleService.SearchAsync(filter, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        FromResult(await _saleService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSaleReceiptRequest request, CancellationToken cancellationToken) =>
        FromResult(await _saleService.CreateAsync(request, cancellationToken), created: true);

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSaleReceiptRequest request, CancellationToken cancellationToken) =>
        FromResult(await _saleService.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/submit")]
    public async Task<IActionResult> Submit(int id, CancellationToken cancellationToken) =>
        FromResult(await _saleService.SubmitForApprovalAsync(id, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, [FromBody] CancelVoucherRequest request, CancellationToken cancellationToken) =>
        FromResult(await _saleService.CancelAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken) =>
        FromResult(await _saleService.ApproveAsync(id, cancellationToken));

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectVoucherRequest request, CancellationToken cancellationToken) =>
        FromResult(await _saleService.RejectAsync(id, request, cancellationToken));
}

[Route("api/v1/approvals")]
public sealed class VoucherApprovalsController : SalesInventoryControllerBase
{
    private readonly IVoucherApprovalService _approvalService;

    public VoucherApprovalsController(IVoucherApprovalService approvalService)
    {
        _approvalService = approvalService;
    }

    [HttpGet]
    public async Task<IActionResult> GetQueue([FromQuery] ApprovalQueueFilterRequest filter, CancellationToken cancellationToken) =>
        FromResult(await _approvalService.GetQueueAsync(filter, cancellationToken));

    [HttpPost("{kind}/{voucherId:int}/submit")]
    public async Task<IActionResult> Submit(VoucherKind kind, int voucherId, CancellationToken cancellationToken) =>
        FromResult(await _approvalService.SubmitAsync(kind, voucherId, cancellationToken));

    [HttpPost("{kind}/{voucherId:int}/approve")]
    public async Task<IActionResult> Approve(VoucherKind kind, int voucherId, CancellationToken cancellationToken) =>
        FromResult(await _approvalService.ApproveAsync(kind, voucherId, cancellationToken));

    [HttpPost("{kind}/{voucherId:int}/reject")]
    public async Task<IActionResult> Reject(
        VoucherKind kind,
        int voucherId,
        [FromBody] RejectVoucherRequest request,
        CancellationToken cancellationToken) =>
        FromResult(await _approvalService.RejectAsync(kind, voucherId, request, cancellationToken));

    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs(
        [FromQuery] VoucherKind? kind,
        [FromQuery] int? voucherId,
        CancellationToken cancellationToken)
    {
        var logs = await _approvalService.GetLogsAsync(kind, voucherId, cancellationToken);
        return Ok(new { succeeded = true, data = logs });
    }
}
