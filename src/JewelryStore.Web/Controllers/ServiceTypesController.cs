using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class ServiceTypesController : AppControllerBase
{
    public ServiceTypesController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index()
    {
        var vm = Store.GetServiceTypesIndex(HasPerm(PreviewAuthConstants.PermManageCatalog));
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ServiceTypeFormVm vm)
    {
        FlashResult(Store.CreateServiceType(vm));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdatePrice(string id, decimal unitPrice)
    {
        FlashResult(Store.UpdateServiceTypePrice(id, unitPrice));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleStatus(string id)
    {
        FlashResult(Store.ToggleServiceTypeStatus(id));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(string id)
    {
        FlashResult(Store.DeleteServiceType(id));
        return RedirectToAction(nameof(Index));
    }
}
