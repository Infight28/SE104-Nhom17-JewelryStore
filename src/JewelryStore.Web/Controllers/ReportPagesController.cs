using System.Globalization;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("reports")]
public sealed class ReportPagesController(ApplicationDbContext db, ICurrentUserAccessor currentUser,
    IAccountingPeriodService periods, IServiceCatalogService catalog, IClock clock,
    ILogger<ReportPagesController> logger) : Controller
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private string CurrentMonth => clock.Today.ToString("yyyy-MM", Invariant);

    [RequireRight(StoreRights.RevenueReport)]
    [HttpGet("revenue")]
    public async Task<IActionResult> Revenue([FromQuery] string? yearMonth, CancellationToken ct)
    {
        var month = RequestedMonth(yearMonth);
        if (!TryMonth(month, out _))
        {
            ModelState.AddModelError("", "Vui lòng chọn tháng hợp lệ (2000–2100).");
            return View(new RevenuePage(month, null));
        }
        try
        {
            var result = await CombinedRevenueReportQuery.LoadAsync(db, currentUser, month, ct);
            if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            if (result.Succeeded && result.Data is not null) return View(new RevenuePage(month, result.Data));
            AddErrors(result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unable to load revenue for {YearMonth}.", month);
            ModelState.AddModelError("", "Chưa thể tải báo cáo doanh thu. Vui lòng thử lại.");
            Response.StatusCode = StatusCodes.Status500InternalServerError;
        }
        return View(new RevenuePage(month, null));
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpGet("period")]
    public async Task<IActionResult> Period([FromQuery] string? yearMonth, CancellationToken ct)
    {
        var month = RequestedMonth(yearMonth);
        if (!TryMonth(month, out var first))
        {
            ModelState.AddModelError("", "Vui lòng chọn tháng hợp lệ (2000–2100).");
            return View(new PeriodPage(month, null, false, false));
        }
        var result = await periods.GetPeriodAsync(first.Year, first.Month, ct);
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (!result.Succeeded) AddErrors(result);
        return View(new PeriodPage(month, result.Data, first > clock.Today, first.AddMonths(1) > clock.Today));
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpPost("period")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePeriod([FromForm] string? yearMonth, [FromForm] string? targetStatus,
        [FromForm] string? reason, [FromForm] bool confirm, CancellationToken ct)
    {
        var month = (yearMonth ?? "").Trim();
        if (!TryMonth(month, out var first))
        { TempData["Error"] = "Tháng kế toán không hợp lệ."; return RedirectToAction(nameof(Period), new { yearMonth = month }); }
        if (!confirm || !ModelState.IsValid || targetStatus is not ("Đã chốt" or "Đã khóa"))
        { TempData["Error"] = "Cần xác nhận thao tác chốt hoặc khóa kỳ. Không hỗ trợ mở lại kỳ."; return RedirectToAction(nameof(Period), new { yearMonth = month }); }
        var normalizedReason = NormalizeOptionalText(reason);
        if (normalizedReason?.Length > 255)
        { TempData["Error"] = "Ghi chú kỳ kế toán không quá 255 ký tự."; return RedirectToAction(nameof(Period), new { yearMonth = month }); }
        try
        {
            var result = await periods.ChangeStatusAsync(new ChangePeriodStatusRequest
            { Year = first.Year, Month = first.Month, TargetStatus = targetStatus, Reason = normalizedReason }, ct);
            if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            TempData[result.Succeeded ? "Success" : "Error"] = result.Message ?? "Không thể thay đổi trạng thái kỳ.";
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            logger.LogWarning(ex, "Write conflict while changing period {YearMonth} to {Status}.", month, targetStatus);
            TempData["Error"] = "Dữ liệu đang được cập nhật; hãy tải lại và thử chốt/khóa kỳ.";
        }
        return RedirectToAction(nameof(Period), new { yearMonth = month });
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpGet("/settings")]
    public async Task<IActionResult> Settings(CancellationToken ct)
    {
        var result = await catalog.GetSettingsAsync(ct);
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (!result.Succeeded || result.Data is null)
        { AddErrors(result); return View(new ServiceRulePage("", null, false)); }
        return View(new ServiceRulePage((result.Data.MinimumPrepaymentRatio * 100m).ToString("0.##", Invariant), null, true));
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpPost("/settings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSettings([FromForm] string? percent, [FromForm] string? note, CancellationToken ct)
    {
        var text = (percent ?? "").Trim();
        var normalized = text.Replace(',', '.');
        decimal value = 0m;
        if (normalized.Length is 0 or > 12 || !normalized.All(c => char.IsAsciiDigit(c) || c == '.')
            || !decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, Invariant, out value)
            || value < 0m || value > 100m || decimal.Round(value, 2) != value)
            ModelState.AddModelError("", "Tỷ lệ trả trước phải từ 0 đến 100%, tối đa 2 chữ số thập phân.");
        var normalizedNote = NormalizeOptionalText(note);
        if (normalizedNote?.Length > 255) ModelState.AddModelError("", "Ghi chú tối đa 255 ký tự.");
        if (ModelState.IsValid)
        {
            try
            {
                var result = await catalog.UpdateSettingsAsync(new UpdateServiceSettingsRequest
                { MinimumPrepaymentRatio = value / 100m, Note = normalizedNote }, ct);
                if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
                if (result.Succeeded)
                { TempData["Success"] = result.Message ?? "Đã cập nhật tỷ lệ trả trước."; return RedirectToAction(nameof(Settings)); }
                AddErrors(result);
            }
            catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
            {
                logger.LogWarning(ex, "Write conflict while saving service settings.");
                ModelState.AddModelError("", "Dữ liệu đang được cập nhật bởi yêu cầu khác. Vui lòng tải lại và thử lại.");
            }
        }
        var current = await catalog.GetSettingsAsync(ct);
        if (current.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (!current.Succeeded) AddErrors(current);
        return View("Settings", new ServiceRulePage(text, note, current.Succeeded && current.Data is not null));
    }

    private string RequestedMonth(string? month) => Request.Query.ContainsKey("yearMonth") ? (month ?? "").Trim() : CurrentMonth;
    private static bool TryMonth(string month, out DateOnly first)
    {
        first = default;
        return !string.IsNullOrWhiteSpace(month) && ValidationHelpers.TryParseYearMonth(month, out first, out _, out _);
    }
    private static string? NormalizeOptionalText(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    private void AddErrors(ServiceResult result)
    {
        if (result.Errors.Count > 0) foreach (var error in result.Errors) ModelState.AddModelError("", error);
        else ModelState.AddModelError("", result.Message ?? "Chưa thể xử lý dữ liệu.");
    }
}
