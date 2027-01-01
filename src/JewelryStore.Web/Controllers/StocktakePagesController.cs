using System.Globalization;
using System.Security.Claims;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("stocktakes")]
public sealed class StocktakePagesController(IStocktakeService stocktakes, IInventoryService inventory,
    IPeriodLockChecker periodLock, IClock clock) : Controller
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private const decimal MaxQuantity = 999999999999999.999m;
    // Phiếu có sẵn mọi sản phẩm còn tồn, mỗi dòng 3 ô; mức mặc định 1024 ô chỉ đủ khoảng 340 sản phẩm.
    private const int MaxFormFields = 4096;
    private string Today => clock.Today.ToString("yyyy-MM-dd", Invariant);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] string? query, [FromQuery] string? confirmationStatus,
        [FromQuery] string? fromDate, [FromQuery] string? toDate, CancellationToken ct)
    {
        var parsedFrom = ParseFilterDate(fromDate, "Từ ngày không hợp lệ.");
        var parsedTo = ParseFilterDate(toDate, "Đến ngày không hợp lệ.");
        var filter = new StocktakeFilterRequest
        {
            Query = string.IsNullOrWhiteSpace(query) ? null : query.Trim(),
            ConfirmationStatus = string.IsNullOrWhiteSpace(confirmationStatus) ? null : confirmationStatus.Trim(),
            FromDate = parsedFrom,
            ToDate = parsedTo
        };
        IReadOnlyList<StocktakeDto> rows = [];
        if (ModelState.IsValid)
        {
            var result = await stocktakes.SearchAsync(filter, ct);
            if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            if (result.Succeeded && result.Data is not null) rows = result.Data;
            else AddErrors(result);
        }
        return View(new StocktakeListPage(filter, rows));
    }

    [RequireRight(StoreRights.Stocktake)]
    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var code = await stocktakes.GetNewCodeAsync(ct);
        if (!code.Succeeded || code.Data is null) return ReadFailure(code);
        return await Editor(new StocktakePageInput { VoucherCode = code.Data, StocktakeDate = Today }, null, ct);
    }

    [RequireRight(StoreRights.Stocktake)]
    [HttpPost("create")]
    [RequestFormLimits(ValueCountLimit = MaxFormFields)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Input")] StocktakePageInput input, CancellationToken ct)
    {
        if (!ValidationHelpers.IsVoucherCodeValid(input.VoucherCode, "KK"))
            ModelState.AddModelError("", "Mã phiếu kiểm kê không hợp lệ. Hãy mở biểu mẫu mới.");
        var dateValid = DateOnly.TryParseExact(input.StocktakeDate, "yyyy-MM-dd", Invariant, DateTimeStyles.None, out var date);
        if (!dateValid || date != clock.Today)
            ModelState.AddModelError("", "Chỉ kiểm kê tại thời điểm hiện tại, không lập hồi tố hoặc ngày tương lai.");
        var (note, lines) = ParseContent(input);
        if (ModelState.IsValid)
        {
            try
            {
                // The backend reads current stock and validates the discrepancy in a transaction.
                // SystemQuantity and Difference are deliberately not accepted from the client.
                var result = await stocktakes.CreateAsync(new CreateStocktakeRequest
                {
                    VoucherCode = input.VoucherCode!, StocktakeDate = date, Note = note, Lines = lines
                }, ct);
                if (result.Succeeded && result.Data is not null)
                {
                    TempData["Success"] = result.Message ?? "Đã lưu phiếu kiểm kê chờ xác nhận.";
                    return RedirectToAction(nameof(Details), new { code = result.Data.VoucherCode });
                }
                if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
                AddErrors(result);
            }
            catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
            { ModelState.AddModelError("", "Dữ liệu đang được cập nhật. Kiểm tra lại và gửi lại cùng mã phiếu."); }
        }
        return await Editor(input, null, ct);
    }

    [RequireRight(StoreRights.Stocktake)]
    [HttpGet("{code}/edit")]
    public async Task<IActionResult> Edit([FromRoute] string code, CancellationToken ct)
    {
        var result = await stocktakes.GetByIdAsync(code, ct);
        if (!result.Succeeded || result.Data is null) return ReadFailure(result);
        var r = result.Data;
        if (!IsCreator(r)) return Forbid();
        if (!await CanEditAsync(r, ct)) return EditBlocked(r.VoucherCode);
        return await Editor(new StocktakePageInput
        {
            Note = r.Note,
            Lines = r.Lines.Select(l => new StocktakePageLineInput
            {
                ProductId = l.ProductId, ActualQuantity = l.ActualQuantity.ToString("0.###", Vietnamese), Reason = l.Reason
            }).ToList()
        }, r, ct);
    }

    [RequireRight(StoreRights.Stocktake)]
    [HttpPost("{code}/edit")]
    [RequestFormLimits(ValueCountLimit = MaxFormFields)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] string code, [Bind(Prefix = "Input")] StocktakePageInput input, CancellationToken ct)
    {
        var result = await stocktakes.GetByIdAsync(code, ct);
        if (!result.Succeeded || result.Data is null) return ReadFailure(result);
        var r = result.Data;
        if (!IsCreator(r)) return Forbid();
        if (!await CanEditAsync(r, ct)) return EditBlocked(r.VoucherCode);
        var (note, lines) = ParseContent(input);
        if (ModelState.IsValid)
        {
            var saved = await stocktakes.UpdateAsync(r.VoucherCode, new UpdateStocktakeRequest { Note = note, Lines = lines }, ct);
            if (saved.Succeeded)
            {
                TempData["Success"] = saved.Message ?? "Đã cập nhật phiếu kiểm kê.";
                return RedirectToAction(nameof(Details), new { code = r.VoucherCode });
            }
            if (saved.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            AddErrors(saved);
        }
        return await Editor(input, r, ct);
    }

    [HttpGet("{code}/details")]
    public async Task<IActionResult> Details([FromRoute] string code, CancellationToken ct)
    {
        var result = await stocktakes.GetByIdAsync(code, ct);
        if (!result.Succeeded || result.Data is null) return ReadFailure(result);
        var r = result.Data;
        var isPending = r.ConfirmationStatus == "Chờ xác nhận";
        var periodsOpen = !isPending || await PeriodsOpenAsync(r, ct);
        var canConfirm = User.IsInRole(AuthConstants.Manager) && isPending
            && !IsCreator(r) && periodsOpen;
        var previous = await stocktakes.GetPreviousDifferencesAsync(r.StocktakeAt, ct);
        if (!previous.Succeeded || previous.Data is null) return ReadFailure(previous);
        return View(new StocktakeDetailPage(r, canConfirm)
        {
            PendingBlockedByClosedPeriod = isPending && !periodsOpen,
            CanEdit = User.HasRight(StoreRights.Stocktake) && isPending && IsCreator(r) && periodsOpen,
            PreviousDifferences = previous.Data
        });
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpPost("{code}/confirm")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm([FromRoute] string code, CancellationToken ct)
    {
        try
        {
            var result = await stocktakes.ConfirmAsync(code, ct);
            if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            if (result.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
            TempData[result.Succeeded ? "Success" : "Error"] = result.Message ?? "Không thể xác nhận kiểm kê.";
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        { TempData["Error"] = "Dữ liệu vừa thay đổi, hãy tải lại phiếu."; }
        return RedirectToAction(nameof(Details), new { code });
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpPost("{code}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject([FromRoute] string code, [FromForm] string? reason, CancellationToken ct)
    {
        var result = await stocktakes.RejectAsync(code, new RejectStocktakeRequest { Reason = reason }, ct);
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (result.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
        TempData[result.Succeeded ? "Success" : "Error"] = result.Message ?? "Không thể từ chối phiếu kiểm kê.";
        return RedirectToAction(nameof(Details), new { code });
    }

    /// <param name="receipt">Phiếu đang sửa; null khi lập phiếu mới.</param>
    private async Task<IActionResult> Editor(StocktakePageInput input, StocktakeDto? receipt, CancellationToken ct)
    {
        // Include discontinued products too: they may still have physical stock.
        var products = await inventory.SearchStockAsync(null, ct);
        if (receipt is not null)
        {
            // Mã, ngày và tồn hệ thống lấy từ phiếu đã lưu, không lấy từ biểu mẫu.
            input.VoucherCode = receipt.VoucherCode;
            input.StocktakeDate = receipt.StocktakeAt.ToString("yyyy-MM-dd", Invariant);
            var recorded = receipt.Lines.ToDictionary(l => l.ProductId, l => l.SystemQuantity, StringComparer.OrdinalIgnoreCase);
            products = products.Select(p => recorded.TryGetValue(p.ProductCode, out var stock) ? p with { CurrentStock = stock } : p).ToList();
        }
        var required = (receipt is null
                ? products.Where(p => p.CurrentStock > 0m).Select(p => p.ProductCode)
                : receipt.Lines.Where(l => l.SystemQuantity > 0m).Select(l => l.ProductId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        input.Lines ??= [];
        var present = input.Lines.Select(l => (l.ProductId ?? "").Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        input.Lines.AddRange(products.Where(p => required.Contains(p.ProductCode) && !present.Contains(p.ProductCode))
            .Select(p => new StocktakePageLineInput { ProductId = p.ProductCode }));
        if (input.Lines.Count == 0) input.Lines.Add(new());
        var previous = await stocktakes.GetPreviousDifferencesAsync(receipt?.StocktakeAt, ct);
        if (!previous.Succeeded || previous.Data is null) return ReadFailure(previous);
        return View("Editor", new StocktakeEditorPage(input, products,
            !await periodLock.IsDateLockedAsync(clock.Today, ct), Today)
        {
            IsEdit = receipt is not null, RequiredProductIds = required, PreviousDifferences = previous.Data
        });
    }

    private (string? Note, List<StocktakeLineRequest> Lines) ParseContent(StocktakePageInput input)
    {
        var note = NormalizeOptionalText(input.Note);
        if (note?.Length > 255) ModelState.AddModelError("", "Ghi chú tối đa 255 ký tự.");
        var lines = new List<StocktakeLineRequest>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (input.Lines is null || input.Lines.Count == 0) ModelState.AddModelError("", "Phiếu phải có ít nhất một sản phẩm.");
        else for (var i = 0; i < input.Lines.Count; i++)
        {
            var l = input.Lines[i];
            var id = (l.ProductId ?? "").Trim();
            if (id.Length is 0 or > 20 || !seen.Add(id))
                ModelState.AddModelError("", $"Dòng {i + 1}: chọn mã sản phẩm hợp lệ, không được lặp.");
            if (!TypedNumber.TryParse(l.ActualQuantity, 3, MaxQuantity, out var quantity))
                ModelState.AddModelError("", $"Dòng {i + 1}: tồn thực tế phải không âm và có tối đa 3 chữ số thập phân; viết 1500 hoặc 1,5, không viết 1.500.");
            var reason = NormalizeOptionalText(l.Reason);
            if (reason?.Length > 255) ModelState.AddModelError("", $"Dòng {i + 1}: lý do tối đa 255 ký tự.");
            lines.Add(new() { ProductId = id, ActualQuantity = quantity, Reason = reason });
        }
        return (note, lines);
    }

    private bool IsCreator(StocktakeDto receipt) =>
        string.Equals(receipt.CreatorId, User.FindFirstValue(ClaimTypes.NameIdentifier), StringComparison.OrdinalIgnoreCase);

    private async Task<bool> PeriodsOpenAsync(StocktakeDto receipt, CancellationToken ct) =>
        !await periodLock.IsDateLockedAsync(DateOnly.FromDateTime(receipt.StocktakeAt), ct)
        && !await periodLock.IsDateLockedAsync(clock.Today, ct);

    private async Task<bool> CanEditAsync(StocktakeDto receipt, CancellationToken ct) =>
        receipt.ConfirmationStatus == "Chờ xác nhận" && await PeriodsOpenAsync(receipt, ct);

    private IActionResult EditBlocked(string code)
    {
        TempData["Error"] = "Chỉ được sửa phiếu kiểm kê chờ xác nhận khi các kỳ liên quan còn mở.";
        return RedirectToAction(nameof(Details), new { code });
    }

    private DateOnly? ParseFilterDate(string? value, string errorMessage)
    {
        var text = (value ?? string.Empty).Trim();
        if (text.Length == 0) return null;
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, out var d) && d.Year is >= 2000 and <= 2100)
            return d;
        ModelState.AddModelError("", errorMessage); return null;
    }

    private static string? NormalizeOptionalText(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    private void AddErrors(ServiceResult result)
    {
        if (result.Errors.Count > 0) foreach (var error in result.Errors) ModelState.AddModelError("", error);
        else ModelState.AddModelError("", result.Message ?? "Chưa thể xử lý dữ liệu.");
    }
    private IActionResult ReadFailure(ServiceResult result) => result.ErrorCode switch
    {
        ServiceErrorCode.Forbidden => Forbid(), ServiceErrorCode.NotFound => NotFound(),
        _ => StatusCode((int)(result.ErrorCode == ServiceErrorCode.None ? ServiceErrorCode.Conflict : result.ErrorCode), result.Message)
    };
}
