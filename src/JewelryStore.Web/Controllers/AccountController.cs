using System.Security.Claims;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountController(AccountAuthenticationService authentication, ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => User.Identity?.IsAuthenticated == true
        ? RedirectToAction(nameof(Index)) : View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await authentication.AuthenticateAsync(model.Username, model.Password, ct);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty,
                "Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản không còn hoạt động.");
            return View(model);
        }
        await HttpContext.SignInAsync(AuthConstants.Scheme,
            AccountAuthenticationService.CreatePrincipal(user), new AuthenticationProperties { IsPersistent = false });
        return !string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)
            ? LocalRedirect(model.ReturnUrl) : RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AuthConstants.Scheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        var (user, error) = await authentication.ChangePasswordAsync(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!, model.CurrentPassword, model.NewPassword, ct);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Không thể đổi mật khẩu.");
            return View(model);
        }
        await HttpContext.SignInAsync(AuthConstants.Scheme,
            AccountAuthenticationService.CreatePrincipal(user), new AuthenticationProperties { IsPersistent = false });
        TempData["Success"] = "Đã đổi mật khẩu. Những phiên đăng nhập khác sẽ cần đăng nhập lại.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpGet]
    public async Task<IActionResult> Users(CancellationToken ct)
    {
        var users = await db.NguoiDungs.AsNoTracking().OrderBy(x => x.MaNV)
            .Select(x => new AccountSummaryViewModel
            {
                MaNV = x.MaNV, TenNV = x.TenNV, TenDangNhap = x.TenDangNhap,
                VaiTro = x.VaiTro, TinhTrang = x.TinhTrang, CoQuyenChuyenNguoc = x.CoQuyenChuyenNguoc
            }).ToListAsync(ct);
        return View(users);
    }

    [HttpGet]
    public IActionResult Antiforgery([FromServices] IAntiforgery antiforgery) =>
        Json(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("~/Views/Shared/AccessDenied.cshtml");
    }
}
