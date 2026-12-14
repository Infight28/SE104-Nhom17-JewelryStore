using JewelryStore.Web.FrontendPreview;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[RequirePerm(PreviewAuthConstants.PermApproveVouchers)]
public sealed class ApprovalsController : AppControllerBase
{
    public ApprovalsController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string type = "all")
    {
        var vm = Store.GetApprovalQueue(CurrentEmployeeId, type);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Approve(string voucherType, string voucherId, string? returnUrl = null)
    {
        var res = Store.ApproveVoucher(CurrentEmployeeId, voucherType, voucherId);
        FlashResult(res);
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reject(string voucherType, string voucherId, string reason, string? returnUrl = null)
    {
        var res = Store.RejectVoucher(CurrentEmployeeId, voucherType, voucherId, reason);
        FlashResult(res);
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }
}
