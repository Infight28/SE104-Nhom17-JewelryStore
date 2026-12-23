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
    private const decimal MaxQuantity = 999999999999999.999m;
    private string Today => clock.Today.ToString("yyyy-MM-dd", Invariant);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] StocktakeFilterRequest filter, CancellationToken ct)
    {
        IReadOnlyList<StocktakeDto> rows = [];
        if (filter.FromDate is { Year: < 2000 or > 2100 } || filter.ToDate is { Year: < 2000 or > 2100 })
            ModelState.AddModelError("", "Ngày tra cứu phải thuộc giai đoạn 2000–2100.");
        if (ModelState.IsValid)
        {
            var result = await stocktakes.SearchAsync(filter, ct);
            if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            if (result.Succeeded && result.Data is not null) rows = result.Data;
            else AddErrors(result);
        }
        return View(new StocktakeListPage(filter, rows));
    }

    [Authorize(Roles = AuthConstants.Warehouse)]
    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var code = await stocktakes.GetNewCodeAsync(ct);
        if (!code.Succeeded || code.Data is null) return ReadFailure(code);
        return await Editor(new StocktakePageInput { VoucherCode = code.Data, StocktakeDate = Today, Lines = [new()] }, ct);
    }

    [Authorize(Roles = AuthConstants.Warehouse)]
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Input")] StocktakePageInput input, CancellationToken ct)
    {
        if (!ValidationHelpers.IsVoucherCodeValid(input.VoucherCode, "KK"))
            ModelState.AddModelError("", "Mã phiếu kiểm kê không hợp lệ. Hãy mở biểu mẫu mới.");
        var dateValid = DateOnly.TryParseExact(input.StocktakeDate, "yyyy-MM-dd", Invariant, DateTimeStyles.None, out var date);
        if (!dateValid || date != clock.Today)
            ModelState.AddModelError("", "Chỉ kiểm kê tại thời điểm hiện tại, không lập hồi tố hoặc ngày tương lai.");
        if (input.Note?.Trim().Length > 255) ModelState.AddModelError("", "Ghi chú tối đa 255 ký tự.");
        var lines = new List<StocktakeLineRequest>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (input.Lines is null || input.Lines.Count == 0) ModelState.AddModelError("", "Phiếu phải có ít nhất một sản phẩm.");
        else for (var i = 0; i < input.Lines.Count; i++)
        {
            var l = input.Lines[i];
            var id = (l.ProductId ?? "").Trim();
            if (id.Length is 0 or > 20 || !seen.Add(id))
                ModelState.AddModelError("", $"Dòng {i + 1}: chọn mã sản phẩm hợp lệ, không được lặp.");
            if (!TryQuantity(l.ActualQuantity, out var quantity))
                ModelState.AddModelError("", $"Dòng {i + 1}: tồn thực tế phải không âm và có tối đa 3 chữ số thập phân.");
            if (l.Reason?.Trim().Length > 255) ModelState.AddModelError("", $"Dòng {i + 1}: lý do tối đa 255 ký tự.");
            lines.Add(new() { ProductId = id, ActualQuantity = quantity, Reason = l.Reason });
        }
        if (ModelState.IsValid)
        {
            try
            {
                // The backend reads current stock and validates the discrepancy in a transaction.
                // SystemQuantity and Difference are deliberately not accepted from the client.
                var result = await stocktakes.CreateAsync(new CreateStocktakeRequest
                {
                    VoucherCode = input.VoucherCode!, StocktakeDate = date, Note = input.Note, Lines = lines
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
        return await Editor(input, ct);
    }

    [HttpGet("{code}/details")]
    public async Task<IActionResult> Details([FromRoute] string code, CancellationToken ct)
    {
        var result = await stocktakes.GetByIdAsync(code, ct);
        if (!result.Succeeded || result.Data is null) return ReadFailure(result);
        var r = result.Data;
        var canConfirm = User.IsInRole(AuthConstants.Manager) && r.ConfirmationStatus == "Chờ xác nhận"
            && !string.Equals(r.CreatorId, User.FindFirstValue(ClaimTypes.NameIdentifier), StringComparison.OrdinalIgnoreCase)
            && !await periodLock.IsDateLockedAsync(DateOnly.FromDateTime(r.StocktakeAt), ct)
            && !await periodLock.IsDateLockedAsync(clock.Today, ct);
        return View(new StocktakeDetailPage(r, canConfirm));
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

    private async Task<IActionResult> Editor(StocktakePageInput input, CancellationToken ct)
    {
        input.Lines ??= [];
        if (input.Lines.Count == 0) input.Lines.Add(new());
        // Include discontinued products too: they may still have physical stock.
        var products = await inventory.SearchStockAsync(null, ct);
        return View("Editor", new StocktakeEditorPage(input, products,
            !await periodLock.IsDateLockedAsync(clock.Today, ct), Today));
    }

    private static bool TryQuantity(string? input, out decimal amount)
    {
        amount = 0m;
        var raw = (input ?? "").Trim().Replace(',', '.');
        return raw.Length is > 0 and <= 32 && raw.All(c => char.IsAsciiDigit(c) || c == '.')
            && decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, Invariant, out amount)
            && amount >= 0m && amount <= MaxQuantity && decimal.Round(amount, 3) == amount;
    }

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
