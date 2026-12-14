using JewelryStore.Web.FrontendPreview;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class CustomersController : AppControllerBase
{
    public CustomersController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Index(string q = "")
    {
        return View(Store.GetCustomersIndex(q));
    }

    [HttpGet]
    public IActionResult History(string phone)
    {
        var vm = Store.GetCustomerHistory(phone);
        if (vm == null)
        {
            TempData["Error"] = $"Không tìm thấy lịch sử khách hàng với số điện thoại {phone}.";
            return RedirectToAction(nameof(Index));
        }
        return View(vm);
    }
}
