using JewelryStore.Web.Data;
using JewelryStore.Web.Services.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace JewelryStore.Web.Controllers.Common;

public sealed class BackendAccessFilter(ApplicationDbContext db, ICurrentUserAccessor currentUser) : IAsyncActionFilter, IAsyncExceptionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var actor = currentUser.GetCurrentUser();
        if (!actor.IsAuthenticated)
        {
            context.Result = new UnauthorizedObjectResult(new { succeeded = false, message = "Bạn cần đăng nhập." });
            return;
        }
        var valid = await BackendRules.ValidateActorAsync(db, actor, context.HttpContext.RequestAborted);
        if (!valid.Succeeded)
        {
            context.Result = new ObjectResult(new { succeeded = false, message = valid.Message }) { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }
        await next();
    }

    public Task OnExceptionAsync(ExceptionContext context)
    {
        if (DatabaseWriteConflicts.IsWriteConflict(context.Exception))
        {
            context.Result = new ConflictObjectResult(new { succeeded = false, message = "Dữ liệu đã thay đổi hoặc mã đã được sử dụng. Hãy tải lại và kiểm tra chứng từ." });
            context.ExceptionHandled = true;
        }
        return Task.CompletedTask;
    }
}
