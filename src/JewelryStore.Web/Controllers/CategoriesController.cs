using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class CategoriesController : AppControllerBase
{
    public CategoriesController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index()
    {
        var vm = Store.GetCategoriesAndUnits(HasPerm(PreviewAuthConstants.PermManageCatalog));
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateCategory(CategoryFormVm vm)
    {
        FlashResult(Store.CreateCategory(vm));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateMargin(string id, decimal profitMarginPercent)
    {
        FlashResult(Store.UpdateCategoryMargin(id, profitMarginPercent));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleCategoryStatus(string id)
    {
        FlashResult(Store.ToggleCategoryStatus(id));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateUnit(UnitFormVm vm)
    {
        FlashResult(Store.CreateUnit(vm));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleUnitStatus(string id)
    {
        FlashResult(Store.ToggleUnitStatus(id));
        return RedirectToAction(nameof(Index));
    }
}
