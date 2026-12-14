using JewelryStore.Web.FrontendPreview;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class DashboardController : AppControllerBase
{
    public DashboardController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index()
    {
        var vm = Store.GetDashboard(CurrentEmployeeId);
        return View(vm);
    }
}
