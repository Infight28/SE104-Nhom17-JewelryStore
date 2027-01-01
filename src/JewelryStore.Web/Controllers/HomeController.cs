using Microsoft.AspNetCore.Diagnostics;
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

    // Chỉ để hiển thị nội dung cho phản hồi lỗi rỗng (xem Program.cs); mã trạng thái gốc được giữ nguyên.
    // Nhận cả POST vì yêu cầu gốc được chạy lại với phương thức cũ.
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult StatusPage() => HttpContext.Features.Get<IStatusCodeReExecuteFeature>() is null
        ? NotFound() : View("~/Views/Shared/StatusPage.cshtml", Response.StatusCode);
}
