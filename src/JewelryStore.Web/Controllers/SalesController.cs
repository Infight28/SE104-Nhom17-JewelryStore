using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class SalesController : AppControllerBase
{
    public SalesController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string q = "", string status = "", string fromDate = "", string toDate = "")
    {
        var vm = Store.GetSalesIndex(q, status, fromDate, toDate, HasPerm(PreviewAuthConstants.PermCreateSale));
        return View(vm);
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        var vm = Store.GetSaleDetail(id, CurrentEmployeeId);
        if (vm == null)
        {
            TempData["Error"] = $"Không tìm thấy phiếu bán hàng {id}.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermCreateSale)]
    [HttpGet]
    public IActionResult Create() => View("Upsert", Store.GetSaleUpsertModel(null));

    [RequirePerm(PreviewAuthConstants.PermCreateSale)]
    [HttpGet]
    public IActionResult Edit(string id)
    {
        var detail = Store.GetSaleDetail(id, CurrentEmployeeId);
        if (detail == null || !detail.CanEdit)
        {
            TempData["Error"] = "Phiếu bán hàng không tồn tại hoặc không thể sửa ở trạng thái hiện tại.";
            return RedirectToAction(nameof(Index));
        }
        return View("Upsert", Store.GetSaleUpsertModel(id));
    }

    [RequirePerm(PreviewAuthConstants.PermCreateSale)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Save(SaleUpsertViewModel vm)
    {
        var res = Store.SaveSale(CurrentEmployeeId, vm);
        if (!res.Ok)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            var fresh = Store.GetSaleUpsertModel(vm.IsEdit ? vm.VoucherId : null);
            vm.Products = fresh.Products;
            vm.AvailableStockMap = fresh.AvailableStockMap;
            vm.Customers = fresh.Customers;
            vm.LowStockThreshold = fresh.LowStockThreshold;
            if (vm.Items == null || vm.Items.Count == 0) vm.Items = fresh.Items;
            return View("Upsert", vm);
        }

        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(Details), new { id = res.CreatedId });
    }

    [RequirePerm(PreviewAuthConstants.PermCreateSale)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(string id, string reason)
    {
        FlashResult(Store.CancelSale(CurrentEmployeeId, id, reason));
        return RedirectToAction(nameof(Details), new { id });
    }
}
