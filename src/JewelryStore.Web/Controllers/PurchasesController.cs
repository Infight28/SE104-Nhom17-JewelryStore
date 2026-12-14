using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class PurchasesController : AppControllerBase
{
    public PurchasesController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string q = "", string supplier = "", string status = "", string fromDate = "", string toDate = "")
    {
        var vm = Store.GetPurchasesIndex(q, supplier, status, fromDate, toDate, HasPerm(PreviewAuthConstants.PermCreatePurchase));
        return View(vm);
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        var vm = Store.GetPurchaseDetail(id, CurrentEmployeeId);
        if (vm == null)
        {
            TempData["Error"] = $"Không tìm thấy phiếu mua hàng {id}.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermCreatePurchase)]
    [HttpGet]
    public IActionResult Create() => View("Upsert", Store.GetPurchaseUpsertModel(null));

    [RequirePerm(PreviewAuthConstants.PermCreatePurchase)]
    [HttpGet]
    public IActionResult Edit(string id)
    {
        var detail = Store.GetPurchaseDetail(id, CurrentEmployeeId);
        if (detail == null || !detail.CanEdit)
        {
            TempData["Error"] = "Phiếu mua hàng không tồn tại hoặc không thể sửa ở trạng thái hiện tại.";
            return RedirectToAction(nameof(Index));
        }
        return View("Upsert", Store.GetPurchaseUpsertModel(id));
    }

    [RequirePerm(PreviewAuthConstants.PermCreatePurchase)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Save(PurchaseUpsertViewModel vm)
    {
        var res = Store.SavePurchase(CurrentEmployeeId, vm);
        if (!res.Ok)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            var fresh = Store.GetPurchaseUpsertModel(vm.IsEdit ? vm.VoucherId : null);
            vm.Suppliers = fresh.Suppliers;
            vm.Products = fresh.Products;
            if (vm.Items == null || vm.Items.Count == 0) vm.Items = fresh.Items;
            return View("Upsert", vm);
        }

        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(Details), new { id = res.CreatedId });
    }

    [RequirePerm(PreviewAuthConstants.PermCreatePurchase)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(string id, string reason)
    {
        FlashResult(Store.CancelPurchase(CurrentEmployeeId, id, reason));
        return RedirectToAction(nameof(Details), new { id });
    }
}
