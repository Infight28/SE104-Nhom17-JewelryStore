using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class ServicesController : AppControllerBase
{
    public ServicesController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string q = "", string approval = "", string progress = "", string fromDate = "", string toDate = "")
    {
        var vm = Store.GetServicesIndex(q, approval, progress, fromDate, toDate, HasPerm(PreviewAuthConstants.PermCreateService));
        return View(vm);
    }

    [HttpGet]
    public IActionResult StatusBoard(string q = "", string lineStatus = "")
    {
        var vm = Store.GetServiceStatusBoard(q, lineStatus, HasPerm(PreviewAuthConstants.PermCreateService));
        return View(vm);
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        var vm = Store.GetServiceDetail(id, CurrentEmployeeId);
        if (vm == null)
        {
            TempData["Error"] = $"Không tìm thấy phiếu dịch vụ {id}.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermCreateService)]
    [HttpGet]
    public IActionResult Create() => View("Upsert", Store.GetServiceUpsertModel(null));

    [RequirePerm(PreviewAuthConstants.PermCreateService)]
    [HttpGet]
    public IActionResult Edit(string id)
    {
        var detail = Store.GetServiceDetail(id, CurrentEmployeeId);
        if (detail == null || !detail.CanEdit)
        {
            TempData["Error"] = "Phiếu dịch vụ không tồn tại hoặc không thể sửa ở trạng thái hiện tại.";
            return RedirectToAction(nameof(Index));
        }
        return View("Upsert", Store.GetServiceUpsertModel(id));
    }

    [RequirePerm(PreviewAuthConstants.PermCreateService)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Save(ServiceUpsertViewModel vm)
    {
        var res = Store.SaveService(CurrentEmployeeId, vm);
        if (!res.Ok)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            var fresh = Store.GetServiceUpsertModel(vm.IsEdit ? vm.VoucherId : null);
            vm.ServiceTypes = fresh.ServiceTypes;
            vm.Customers = fresh.Customers;
            vm.MinPrepayPercent = fresh.MinPrepayPercent;
            if (vm.Items == null || vm.Items.Count == 0) vm.Items = fresh.Items;
            return View("Upsert", vm);
        }

        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(Details), new { id = res.CreatedId });
    }

    [RequirePerm(PreviewAuthConstants.PermCreateService)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(string id, string reason)
    {
        FlashResult(Store.CancelService(CurrentEmployeeId, id, reason));
        return RedirectToAction(nameof(Details), new { id });
    }

    [RequirePerm(PreviewAuthConstants.PermCreateService)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CollectPayment(string id, int lineId, decimal additionalAmount)
    {
        FlashResult(Store.CollectServicePayment(CurrentEmployeeId, id, lineId, additionalAmount));
        return RedirectToAction(nameof(Details), new { id });
    }

    [RequirePerm(PreviewAuthConstants.PermCreateService)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeliverLine(string id, int lineId, string? returnUrl = null)
    {
        FlashResult(Store.DeliverServiceLine(CurrentEmployeeId, id, lineId));
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id });
    }
}
