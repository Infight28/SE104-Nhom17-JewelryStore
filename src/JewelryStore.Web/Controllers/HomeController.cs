using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public class HomeController : Controller
{
    // Prototype cũ được đưa vào Razor View làm cầu nối; chưa phải frontend MVC nhiều trang.
    public IActionResult Index() => View("~/Views/Prototype/Index.cshtml");

    public IActionResult Error() => View("~/Views/Shared/Error.cshtml");
}
