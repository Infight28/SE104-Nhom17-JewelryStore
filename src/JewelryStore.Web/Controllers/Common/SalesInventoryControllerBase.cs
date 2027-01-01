using JewelryStore.Web.Models.DTOs.Common;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers.Common;

[ApiController]
[ServiceFilter(typeof(BackendAccessFilter))]
public abstract class SalesInventoryControllerBase : ControllerBase
{
    protected IActionResult FromResult(ServiceResult result)
    {
        if (result.Succeeded)
        {
            return Ok(new { succeeded = true, message = result.Message });
        }

        return MapError(result);
    }

    protected IActionResult FromResult<T>(ServiceResult<T> result, bool created = false)
    {
        if (result.Succeeded)
        {
            var payload = new { succeeded = true, message = result.Message, data = result.Data };
            return created ? StatusCode(StatusCodes.Status201Created, payload) : Ok(payload);
        }

        return MapError(result);
    }

    // Nhân viên bán hàng nhận bản dữ liệu không có giá mua và tỷ lệ lợi nhuận.
    protected IActionResult FromResult<T>(ServiceResult<T> result, Func<T, object> salesStaffView) =>
        result.Succeeded && User.HidesCost()
            ? Ok(new { succeeded = true, message = result.Message, data = salesStaffView(result.Data!) })
            : FromResult(result);

    private IActionResult MapError(ServiceResult result)
    {
        var payload = new
        {
            succeeded = false,
            message = result.Message,
            errors = result.Errors
        };

        return result.ErrorCode switch
        {
            ServiceErrorCode.ValidationError => BadRequest(payload),
            ServiceErrorCode.Forbidden => StatusCode(StatusCodes.Status403Forbidden, payload),
            ServiceErrorCode.NotFound => NotFound(payload),
            ServiceErrorCode.Conflict => Conflict(payload),
            _ => BadRequest(payload)
        };
    }
}
