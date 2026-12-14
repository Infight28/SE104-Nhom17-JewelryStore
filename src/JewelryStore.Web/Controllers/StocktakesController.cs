using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class StocktakesController : AppControllerBase
{
    public StocktakesController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string q = "", string status = "")
    {
        var vm = Store.GetStocktakesIndex(q, status, HasPerm(PreviewAuthConstants.PermCreateStocktake));
        return View(vm);
    }

    [HttpGet]
    public IActionResult Details(string id)
    {
        var vm = Store.GetStocktakeDetail(id, CurrentEmployeeId);
        if (vm == null)
        {
            TempData["Error"] = $"Không tìm thấy phiếu kiểm kê {id}.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermCreateStocktake)]
    [HttpGet]
    public IActionResult Create(string? date = null)
    {
        return View(Store.GetStocktakeCreateModel(date));
    }

    [RequirePerm(PreviewAuthConstants.PermCreateStocktake)]
    [HttpGet]
    public IActionResult StockAsOf(string date)
    {
        var result = Store.GetStockAsOfDate(date);
        return Json(new
        {
            ok = result.Ok,
            locked = result.Locked,
            date = result.NormalizedDate,
            error = result.Error,
            items = result.Items
        });
    }

    [RequirePerm(PreviewAuthConstants.PermCreateStocktake)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(string stocktakeDate, string note, List<StocktakeLineInputVm> items)
    {
        var res = Store.CreateStocktake(CurrentEmployeeId, stocktakeDate, note, items);
        if (!res.Ok)
        {
            TempData["Error"] = res.Message;
            var vm = Store.GetStocktakeCreateModel(stocktakeDate);
            vm.Note = note;
            return View(vm);
        }

        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(Details), new { id = res.CreatedId });
    }
}
