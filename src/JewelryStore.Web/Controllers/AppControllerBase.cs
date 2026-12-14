using JewelryStore.Web.FrontendPreview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[Authorize(AuthenticationSchemes = PreviewAuthConstants.AuthScheme)]
public abstract class AppControllerBase : Controller
{
    protected IPreviewJewelryStore Store { get; }

    protected AppControllerBase(IPreviewJewelryStore store)
    {
        Store = store;
    }

    protected string CurrentEmployeeId => User.FindFirst(PreviewAuthConstants.ClaimEmployeeId)?.Value ?? "";

    protected bool HasPerm(string permKey) => Store.UserHasPermission(CurrentEmployeeId, permKey);

    protected void FlashResult(OperationResult result)
    {
        if (result.Ok) TempData["Success"] = result.Message;
        else TempData["Error"] = result.Message;
    }
}
