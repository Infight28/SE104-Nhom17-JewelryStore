using JewelryStore.Web.FrontendPreview;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[RequirePerm(PreviewAuthConstants.PermViewReports)]
public sealed class ReportsController : AppControllerBase
{
    public ReportsController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Inventory(int? month, int? year)
    {
        var m = month ?? DateTime.Today.Month;
        var y = year ?? DateTime.Today.Year;
        var vm = Store.GetInventoryReport(m, y, HasPerm(PreviewAuthConstants.PermClosePeriod));
        return View(vm);
    }

    [RequirePerm(PreviewAuthConstants.PermClosePeriod)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangePeriod(int month, int year, string periodAction)
    {
        FlashResult(Store.ChangePeriodStatus(CurrentEmployeeId, month, year, periodAction));
        return RedirectToAction(nameof(Inventory), new { month, year });
    }

    [HttpGet]
    public IActionResult Revenue(string fromDate = "", string toDate = "")
    {
        var vm = Store.GetRevenueReport(fromDate, toDate);
        return View(vm);
    }
}
