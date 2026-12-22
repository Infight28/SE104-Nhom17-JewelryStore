using System.Globalization;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[Authorize(Roles = AuthConstants.Manager + "," + AuthConstants.Warehouse)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class InventoryReportsController(
    ISalesInventoryReportService reports,
    IClock clock,
    ILogger<InventoryReportsController> logger) : Controller
{
    [HttpGet("/reports/inventory")]
    public async Task<IActionResult> Index([FromQuery] string? yearMonth, CancellationToken cancellationToken)
    {
        var model = new InventoryReportViewModel
        {
            YearMonth = Request.Query.ContainsKey(nameof(yearMonth))
                ? yearMonth?.Trim() ?? string.Empty
                : clock.Today.ToString("yyyy-MM", CultureInfo.InvariantCulture)
        };

        if (string.IsNullOrWhiteSpace(model.YearMonth))
        {
            ModelState.AddModelError(nameof(model.YearMonth), "Vui lòng chọn tháng báo cáo.");
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(model);
        }

        if (!ValidationHelpers.TryParseYearMonth(model.YearMonth, out _, out _, out var normalizedMonth))
        {
            ModelState.AddModelError(nameof(model.YearMonth), "Tháng báo cáo phải có dạng yyyy-MM, từ năm 2000 đến năm 2100.");
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View(model);
        }

        model.YearMonth = normalizedMonth;
        ModelState.Remove(nameof(model.YearMonth));

        try
        {
            var result = await reports.GetMonthlyInventoryReportAsync(model.YearMonth, cancellationToken);
            if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();

            if (result.Succeeded && result.Data is not null)
            {
                model.Report = result.Data;
                return View(model);
            }

            var errorKey = result.ErrorCode == ServiceErrorCode.ValidationError
                ? nameof(model.YearMonth) : string.Empty;
            foreach (var error in result.Errors)
                ModelState.AddModelError(errorKey, error);
            if (result.Errors.Count == 0)
                ModelState.AddModelError(string.Empty, "Chưa thể tải báo cáo tồn kho. Vui lòng thử lại sau.");

            Response.StatusCode = result.ErrorCode switch
            {
                ServiceErrorCode.ValidationError => StatusCodes.Status400BadRequest,
                ServiceErrorCode.NotFound => StatusCodes.Status404NotFound,
                ServiceErrorCode.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Unable to load inventory report for {YearMonth}.", model.YearMonth);
            ModelState.AddModelError(string.Empty, "Chưa thể tải báo cáo tồn kho. Vui lòng thử lại sau.");
            Response.StatusCode = StatusCodes.Status500InternalServerError;
        }

        return View(model);
    }
}
