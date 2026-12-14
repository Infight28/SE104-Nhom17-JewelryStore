using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[RequirePerm(PreviewAuthConstants.PermManageSettings)]
public sealed class SettingsController : AppControllerBase
{
    public SettingsController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index() => View(Store.GetSettings());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(StoreSettingsVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var res = Store.UpdateSettings(vm);
        if (!res.Ok)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            return View(vm);
        }
        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(Index));
    }
}
