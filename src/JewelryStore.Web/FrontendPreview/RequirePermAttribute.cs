using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace JewelryStore.Web.FrontendPreview;

/// <summary>
/// Kiểm tra phân quyền thực tế ở phía Server (trả HTTP 403 / AccessDenied nếu người dùng
/// truy cập trực tiếp URL không thuộc quyền, bao gồm khóa cứng Quản lý không được lập/sửa/hủy 4 loại phiếu).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermAttribute : Attribute, IAuthorizationFilter
{
    public string Permission { get; }

    public RequirePermAttribute(string permission)
    {
        Permission = permission;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user?.Identity is not { IsAuthenticated: true })
        {
            context.Result = new ChallengeResult(PreviewAuthConstants.AuthScheme);
            return;
        }

        var store = context.HttpContext.RequestServices.GetRequiredService<IPreviewJewelryStore>();
        var empId = user.FindFirst(PreviewAuthConstants.ClaimEmployeeId)?.Value ?? "";
        if (!store.UserHasPermission(empId, Permission))
        {
            context.Result = new ForbidResult(PreviewAuthConstants.AuthScheme);
        }
    }
}
