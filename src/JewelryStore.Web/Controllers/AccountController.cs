using System.Security.Claims;
using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

public sealed class AccountController : Controller
{
    private readonly IPreviewJewelryStore _store;

    public AccountController(IPreviewJewelryStore store)
    {
        _store = store;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User?.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            return View(vm);
        }

        var user = _store.Authenticate(vm.Username, vm.Password);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không chính xác.");
            return View(vm);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role),
            new(PreviewAuthConstants.ClaimEmployeeId, user.EmployeeId),
            new(PreviewAuthConstants.ClaimFullName, user.FullName)
        };

        var identity = new ClaimsIdentity(claims, PreviewAuthConstants.AuthScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(PreviewAuthConstants.AuthScheme, principal);

        TempData["Success"] = $"Xin chào {user.FullName} ({user.RoleDisplay}).";
        if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
        {
            return Redirect(vm.ReturnUrl);
        }
        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize(AuthenticationSchemes = PreviewAuthConstants.AuthScheme)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(PreviewAuthConstants.AuthScheme);
        TempData["Info"] = "Bạn đã đăng xuất khỏi hệ thống quản lý nội bộ.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize(AuthenticationSchemes = PreviewAuthConstants.AuthScheme)]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize(AuthenticationSchemes = PreviewAuthConstants.AuthScheme)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ChangePassword(ChangePasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var empId = User.FindFirst(PreviewAuthConstants.ClaimEmployeeId)?.Value ?? "";
        var res = _store.ChangePassword(empId, vm.CurrentPassword, vm.NewPassword);
        if (!res.Ok)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            return View(vm);
        }

        TempData["Success"] = res.Message;
        return RedirectToAction("Index", "Dashboard");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("~/Views/Shared/AccessDenied.cshtml");
    }
}
