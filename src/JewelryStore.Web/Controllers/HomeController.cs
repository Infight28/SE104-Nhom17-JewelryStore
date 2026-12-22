using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace JewelryStore.Web.Controllers;

public class HomeController(IHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction("Index", "Account");

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Prototype() => environment.IsDevelopment()
        ? View("~/Views/Prototype/Index.cshtml") : NotFound();

    [AllowAnonymous]
    public IActionResult Error() => View("~/Views/Shared/Error.cshtml");
}
