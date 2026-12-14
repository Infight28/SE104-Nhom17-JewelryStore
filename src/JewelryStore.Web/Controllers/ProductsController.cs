using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class ProductsController : AppControllerBase
{
    public ProductsController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string q = "", string category = "", string status = "")
    {
        var vm = Store.GetProductsIndex(q, category, status, HasPerm(PreviewAuthConstants.PermManageCatalog));
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpGet]
    public IActionResult Create() => View("Upsert", Store.GetProductUpsertModel(null));

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpGet]
    public IActionResult Edit(string id)
    {
        var vm = Store.GetProductUpsertModel(id);
        if (!vm.IsEdit)
        {
            TempData["Error"] = $"Không tìm thấy sản phẩm {id}.";
            return RedirectToAction(nameof(Index));
        }
        return View("Upsert", vm);
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Save(ProductUpsertViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            var fresh = Store.GetProductUpsertModel(vm.IsEdit ? vm.ProductId : null);
            vm.Categories = fresh.Categories;
            vm.AvailableImages = fresh.AvailableImages;
            return View("Upsert", vm);
        }

        var res = Store.SaveProduct(vm);
        if (!res.Ok)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            var fresh = Store.GetProductUpsertModel(vm.IsEdit ? vm.ProductId : null);
            vm.Categories = fresh.Categories;
            vm.AvailableImages = fresh.AvailableImages;
            return View("Upsert", vm);
        }

        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleStatus(string id)
    {
        FlashResult(Store.ToggleProductStatus(id));
        return RedirectToAction(nameof(Index));
    }

    [RequirePerm(PreviewAuthConstants.PermManageCatalog)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(string id)
    {
        FlashResult(Store.DeleteProduct(id));
        return RedirectToAction(nameof(Index));
    }
}
