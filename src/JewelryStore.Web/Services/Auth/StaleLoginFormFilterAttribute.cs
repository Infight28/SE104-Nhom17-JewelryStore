using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace JewelryStore.Web.Services.Auth;

/// <summary>
/// Form đăng nhập mở từ trước (ví dụ đã đăng nhập ở tab khác) có mã chống giả mạo không còn hợp lệ.
/// Yêu cầu vẫn bị từ chối, nhưng người dùng được đưa về trang đăng nhập kèm thông báo thay vì trang trắng.
/// Yêu cầu không gửi kèm mã vẫn nhận 400 như cũ.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class StaleLoginFormFilterAttribute : Attribute, IAlwaysRunResultFilter
{
    public const string Message = "Trang đã cũ, vui lòng thử lại.";
    private const string TokenField = "__RequestVerificationToken";

    public void OnResultExecuting(ResultExecutingContext context)
    {
        var http = context.HttpContext;
        if (context.Result is not IAntiforgeryValidationFailedResult
            || !http.Request.HasFormContentType
            || string.IsNullOrEmpty(http.Request.Form[TokenField])) return;

        var tempData = http.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http);
        // Đã đăng nhập thì trang đăng nhập tự chuyển tới Tổng quan, nên nói rõ đang dùng tài khoản nào.
        tempData["Warning"] = http.User.Identity?.IsAuthenticated == true
            ? $"{Message} Bạn đang đăng nhập bằng tài khoản {http.User.FindFirstValue(ClaimTypes.Name)}."
            : Message;
        // Bộ lọc chống giả mạo dừng xử lý trước khi MVC tự lưu TempData.
        tempData.Save();

        var returnUrl = http.Request.Form["ReturnUrl"].ToString();
        context.Result = new RedirectToActionResult("Login", "Account",
            returnUrl.Length == 0 ? null : new { returnUrl });
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}
