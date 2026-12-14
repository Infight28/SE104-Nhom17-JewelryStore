using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class SuppliersController : AppControllerBase
{
    public SuppliersController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string q = "")
    {
        var vm = Store.GetSuppliersIndex(q, HasPerm(PreviewAuthConstants.PermManageCatalog));
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(SupplierFormVm vm)
    {
        FlashResult(Store.CreateSupplier(vm));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleStatus(string id)
    {
        FlashResult(Store.ToggleSupplierStatus(id));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(string id)
    {
        FlashResult(Store.DeleteSupplier(id));
        return RedirectToAction(nameof(Index));
    }
}
