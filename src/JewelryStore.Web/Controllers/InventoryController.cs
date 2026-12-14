using JewelryStore.Web.FrontendPreview;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class InventoryController : AppControllerBase
{
    public InventoryController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Lookup(string q = "", string category = "", string stock = "all")
    {
        var vm = Store.GetInventoryLookup(q, category, stock);
        return View(vm);
    }
}
