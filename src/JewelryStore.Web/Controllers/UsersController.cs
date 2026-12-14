using JewelryStore.Web.FrontendPreview;
using JewelryStore.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[RequirePerm(PreviewAuthConstants.PermManagePermissions)]
public sealed class UsersController : AppControllerBase
{
    public UsersController(IPreviewJewelryStore store) : base(store) { }

    [HttpGet]
    public IActionResult Permissions()
    {
        return View(Store.GetPermissionMatrix());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdatePermissions(string employeeId, List<string>? permissions)
    {
        FlashResult(Store.UpdateUserPermissions(CurrentEmployeeId, employeeId, permissions ?? new List<string>()));
        return RedirectToAction(nameof(Permissions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetDefault(string employeeId)
    {
        FlashResult(Store.ResetRoleDefaultPermissions(CurrentEmployeeId, employeeId));
        return RedirectToAction(nameof(Permissions));
    }
}
