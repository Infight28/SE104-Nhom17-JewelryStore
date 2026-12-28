using System.Globalization;
using System.Security.Claims;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("service-vouchers")]
public sealed class ServicePagesController(IServiceOrderService orders, IServicePaymentService payments,
    IServiceCatalogService catalog, IPeriodLockChecker periodLock, IClock clock,
    ApplicationDbContext db) : Controller
{
    private const decimal MaxMoney = 99999999999999999.99m;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private bool IsSales => User.IsInRole(AuthConstants.Sales);
    private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string Today => clock.Today.ToString("yyyy-MM-dd", Invariant);

    [HttpGet("")]
    public Task<IActionResult> Index([FromQuery] string? query, [FromQuery] string? progressStatus,
        [FromQuery] string? fromDate, [FromQuery] string? toDate, CancellationToken ct) =>
        ListPage(query, progressStatus, fromDate, toDate, false, null, ct);

    [HttpGet("status")]
    public Task<IActionResult> StatusBoard([FromQuery] string? query, [FromQuery] string? progressStatus,
        [FromQuery] string? fromDate, [FromQuery] string? toDate,
        [FromQuery] string? lineStatus, CancellationToken ct) =>
        ListPage(query, progressStatus, fromDate, toDate, true, lineStatus, ct);

    private async Task<IActionResult> ListPage(string? query, string? progressStatus, string? fromDate,
        string? toDate, bool statusBoard, string? lineStatus, CancellationToken ct)
    {
        IReadOnlyList<ServiceOrderDto> rows = [];
        var parsedFrom = ParseFilterDate(fromDate, "Từ ngày không hợp lệ.");
        var parsedTo = ParseFilterDate(toDate, "Đến ngày không hợp lệ.");
        var filter = new ServiceOrderFilterRequest
        {
            Query = string.IsNullOrWhiteSpace(query) ? null : query.Trim(),
            ProgressStatus = string.IsNullOrWhiteSpace(progressStatus) ? null : progressStatus.Trim(),
            FromDate = parsedFrom,
            ToDate = parsedTo
        };
        if (!string.IsNullOrWhiteSpace(lineStatus) && lineStatus is not ("Chưa giao" or "Đã giao"))
            ModelState.AddModelError("", "Tình trạng dòng dịch vụ không hợp lệ.");
        if (ModelState.IsValid)
        {
            // The backend searches the actual receipt number, name and stored phone.
            var r = await orders.SearchAsync(filter, ct);
            if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            if (r.Succeeded && r.Data is not null) rows = r.Data;
            else AddErrors(r);
        }
        return View("Index", new ServiceVoucherListPage(filter, rows, statusBoard, lineStatus));
    }

    [Authorize(Roles = AuthConstants.Sales)]
    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var code = await orders.GetNewCodeAsync(ct);
        if (!code.Succeeded || code.Data is null) return ReadFailure(code);
        var paymentCode = await payments.GetNewCodeAsync(ct);
        if (!paymentCode.Succeeded || paymentCode.Data is null) return ReadFailure(paymentCode);
        return await Editor(new ServiceVoucherInput
        {
            VoucherCode = code.Data, InitialPaymentCode = paymentCode.Data, VoucherDate = Today,
            Lines = [new() { DeliveryDate = Today }]
        }, ct);
    }

    [Authorize(Roles = AuthConstants.Sales)]
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Input")] ServiceVoucherInput input, CancellationToken ct)
    {
        var date = ParseDate(input.VoucherDate, "Ngày lập phiếu");
        if (!ValidationHelpers.IsVoucherCodeValid(input.VoucherCode, "DV"))
            ModelState.AddModelError("", "Mã phiếu dịch vụ không hợp lệ. Hãy mở biểu mẫu mới.");
        if (!ValidationHelpers.IsVoucherCodeValid(input.InitialPaymentCode, "TD"))
            ModelState.AddModelError("", "Mã thu trả trước không hợp lệ. Hãy mở biểu mẫu mới.");
        var customerName = NormalizeOptionalText(input.CustomerName);
        if (customerName is null || customerName.Length > 100)
            ModelState.AddModelError("", "Tên khách hàng phải có nội dung, tối đa 100 ký tự.");
        if (!ValidationHelpers.IsValidVietnamPhone(input.CustomerPhone, required: true))
            ModelState.AddModelError("", "Số điện thoại khách hàng không hợp lệ.");
        if (!ValidMethod(input.PaymentMethod)) ModelState.AddModelError("", "Phương thức thanh toán không hợp lệ.");
        var lines = ParseLines(input);
        if (ModelState.IsValid)
        {
            var r = await orders.CreateAsync(new CreateServiceOrderRequest
            {
                VoucherCode = input.VoucherCode!, InitialPaymentCode = input.InitialPaymentCode,
                VoucherDate = date, CustomerName = customerName!, CustomerPhone = input.CustomerPhone!,
                PaymentMethod = input.PaymentMethod!, Lines = lines
            }, ct);
            if (r.Succeeded && r.Data is not null)
            {
                TempData["Success"] = "Đã lưu phiếu dịch vụ. Khoản trả trước (nếu có) đã được ghi nhận.";
                return RedirectToAction(nameof(Details), new { code = r.Data.VoucherId });
            }
            if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            AddErrors(r);
        }
        // Never generate a different voucher/payment code on a rejected submission.
        return await Editor(input, ct);
    }

    [HttpGet("{code}/details")]
    public Task<IActionResult> Details([FromRoute] string code, CancellationToken ct) =>
        DetailPage(code, null, ct);

    [Authorize(Roles = AuthConstants.Sales)]
    [HttpPost("{code}/collect")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Collect([FromRoute] string code,
        [Bind(Prefix = "Payment")] ServiceCollectInput input, CancellationToken ct)
    {
        var date = ParseDate(input.PaymentDate, "Ngày thu");
        if (!ValidationHelpers.IsVoucherCodeValid(input.PaymentCode, "TD"))
            ModelState.AddModelError("", "Mã phiếu thu không hợp lệ. Hãy mở lại chi tiết phiếu.");
        if (!TryMoney(input.Amount, out var amount) || amount <= 0m)
            ModelState.AddModelError("", "Số tiền thu phải dương, tối đa hai chữ số thập phân. Ví dụ: 100000 hoặc 100.000.");
        if (!ValidMethod(input.PaymentMethod)) ModelState.AddModelError("", "Phương thức thanh toán không hợp lệ.");
        var note = NormalizeOptionalText(input.Note);
        if (note?.Length > 255) ModelState.AddModelError("", "Ghi chú thu tiền tối đa 255 ký tự.");
        if (ModelState.IsValid)
        {
            // Route is authoritative. No client-supplied total, remaining balance or actor is used.
            var r = await payments.CollectPaymentAsync(new CollectServicePaymentRequest
            {
                PaymentCode = input.PaymentCode!, ServiceVoucherId = code, PaymentDate = date,
                Amount = amount, PaymentMethod = input.PaymentMethod!, Note = note
            }, ct);
            if (r.Succeeded)
            {
                TempData["Success"] = "Đã ghi nhận khoản thực thu dịch vụ.";
                return RedirectToAction(nameof(Details), new { code });
            }
            if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
            if (r.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
            AddErrors(r);
        }
        // Preserve the submitted payment code even on a conflict to prevent accidental replay as a new payment.
        return await DetailPage(code, input, ct);
    }

    [Authorize(Roles = AuthConstants.Sales)]
    [HttpPost("{code}/lines/{lineId:long}/deliver")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deliver([FromRoute] string code, [FromRoute] long lineId,
        [FromForm] string? note, CancellationToken ct)
    {
        var normalizedNote = NormalizeOptionalText(note);
        if (!ModelState.IsValid || normalizedNote?.Length > 500)
        {
            TempData["Error"] = "Ghi chú tối đa 500 ký tự.";
            return RedirectToAction(nameof(Details), new { code });
        }
        var r = await orders.DeliverLineAsync(code, lineId, new DeliverServiceLineRequest { Note = normalizedNote }, ct);
        return StatusResult(code, r);
    }

    // Reversal is a per-account right restricted strictly to active sales staff.
    [Authorize(Roles = AuthConstants.Sales)]
    [HttpPost("{code}/lines/{lineId:long}/revert")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revert([FromRoute] string code, [FromRoute] long lineId,
        [FromForm] string? reason, [FromForm] string? note, CancellationToken ct)
    {
        if (!await HasRevertRight(ct)) return Forbid();
        var normalizedReason = NormalizeOptionalText(reason);
        var normalizedNote = NormalizeOptionalText(note);
        if (!ModelState.IsValid || normalizedReason is null || normalizedReason.Length > 500 || normalizedNote?.Length > 500)
        {
            TempData["Error"] = "Phải nhập lý do chuyển ngược, tối đa 500 ký tự; ghi chú tối đa 500 ký tự.";
            return RedirectToAction(nameof(Details), new { code });
        }
        var r = await orders.RevertLineStatusAsync(code, lineId,
            new RevertServiceLineRequest { Reason = normalizedReason, Note = normalizedNote }, ct);
        return StatusResult(code, r);
    }

    private Task<bool> HasRevertRight(CancellationToken ct) =>
        !IsSales
            ? Task.FromResult(false)
            : db.NguoiDungs.AsNoTracking().AnyAsync(x =>
                x.MaNV == ActorId
                && x.VaiTro == AuthConstants.Sales
                && x.TinhTrang == AuthConstants.ActiveStatus
                && x.CoQuyenChuyenNguoc, ct);

    private async Task<IActionResult> DetailPage(string code, ServiceCollectInput? payment, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(code, ct);
        if (!order.Succeeded || order.Data is null) return ReadFailure(order);
        var receipts = await payments.GetByServiceVoucherIdAsync(code, ct);
        if (!receipts.Succeeded || receipts.Data is null) return ReadFailure(receipts);
        // Both reads are fresh. If a simultaneous receipt arrived between queries, display the collected
        // sum from the receipt list consistently with its own balance, without writing anything.
        var current = order.Data with { TotalCollected = receipts.Data.Sum(x => x.Amount) };
        var open = !await periodLock.IsDateLockedAsync(clock.Today, ct);
        var canCollect = IsSales && open && current.TotalRemaining > 0m;
        if (payment is null)
        {
            payment = new ServiceCollectInput { PaymentDate = Today };
            if (canCollect)
            {
                var next = await payments.GetNewCodeAsync(ct);
                if (!next.Succeeded || next.Data is null) return ReadFailure(next);
                payment.PaymentCode = next.Data;
            }
        }
        return View("Details", new ServiceVoucherDetailPage(current, receipts.Data, payment,
            canCollect, IsSales && open, open && await HasRevertRight(ct), open, Today));
    }

    private async Task<IActionResult> Editor(ServiceVoucherInput input, CancellationToken ct)
    {
        input.Lines ??= [];
        if (input.Lines.Count == 0) input.Lines.Add(new() { DeliveryDate = Today });
        var types = await catalog.SearchAsync(null, ct);
        var settings = await catalog.GetSettingsAsync(ct);
        if (types.ErrorCode == ServiceErrorCode.Forbidden || settings.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (!types.Succeeded) AddErrors(types);
        if (!settings.Succeeded) AddErrors(settings);
        decimal? ratio = settings.Data?.MinimumPrepaymentRatio;
        var ratioValid = ratio.HasValue && ratio.Value is >= 0m and <= 1m && decimal.Round(ratio.Value, 4) == ratio.Value;
        if (!ratioValid) ModelState.AddModelError("", "Chưa có tỷ lệ trả trước hợp lệ; quản lý cần kiểm tra quy định.");
        var open = !await periodLock.IsDateLockedAsync(clock.Today, ct);
        if (!open) ModelState.AddModelError("", "Kỳ hiện tại đã chốt hoặc khóa; không thể lập phiếu dịch vụ.");
        var selected = input.Lines.Select(x => x.ServiceTypeId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var available = (types.Data ?? Array.Empty<ServiceTypeDto>()).Where(x => x.IsActive || selected.Contains(x.Id)).ToArray();
        var hasActive = available.Any(x => x.IsActive);
        if (!hasActive) ModelState.AddModelError("", "Chưa có dịch vụ đang hoạt động. Quản lý cần bổ sung danh mục dịch vụ.");
        return View("Editor", new ServiceVoucherEditorPage(input, available, ratioValid ? ratio : null, Today,
            types.Succeeded && settings.Succeeded && ratioValid && open && hasActive));
    }

    private List<ServiceOrderLineRequest> ParseLines(ServiceVoucherInput input)
    {
        var result = new List<ServiceOrderLineRequest>();
        if (input.Lines is null || input.Lines.Count == 0)
        {
            ModelState.AddModelError("", "Phiếu dịch vụ cần ít nhất một dòng."); return result;
        }
        for (var i = 0; i < input.Lines.Count; i++)
        {
            var l = input.Lines[i]; var label = $"Dòng {i + 1}: ";
            var id = (l.ServiceTypeId ?? "").Trim();
            if (id.Length is 0 or > 20) ModelState.AddModelError("", label + "Vui lòng chọn loại dịch vụ.");
            var q = (l.Quantity ?? "").Trim();
            if (!int.TryParse(q, NumberStyles.None, Invariant, out var qty) || qty <= 0)
                ModelState.AddModelError("", label + "Số lượng phải là số nguyên dương.");
            if (!TryMoney(l.ExtraCost, out var extra)) ModelState.AddModelError("", label + "Chi phí riêng không hợp lệ.");
            if (!TryMoney(l.PrepaidAmount, out var prepaid)) ModelState.AddModelError("", label + "Tiền trả trước không hợp lệ.");
            var delivery = ParseDate(l.DeliveryDate, label + "Ngày giao dự kiến");
            if (delivery.HasValue && delivery.Value < clock.Today) ModelState.AddModelError("", label + "Ngày giao không được trước ngày lập.");
            var description = NormalizeOptionalText(l.ItemDescription);
            var condition = NormalizeOptionalText(l.IntakeCondition);
            var note = NormalizeOptionalText(l.Note);
            var hasDescription = description is not null;
            var hasCondition = condition is not null;
            if (hasDescription != hasCondition || (hasDescription && qty != 1))
                ModelState.AddModelError("", label + "Khi nhận giữ món đồ, số lượng phải bằng 1 và phải ghi cả mô tả lẫn tình trạng tiếp nhận.");
            if (description?.Length > 500 || condition?.Length > 500 || note?.Length > 500)
                ModelState.AddModelError("", label + "Mô tả, tình trạng tiếp nhận và ghi chú tối đa 500 ký tự mỗi trường.");
            result.Add(new ServiceOrderLineRequest { ServiceTypeId = id, ExtraCost = extra, Quantity = qty,
                PrepaidAmount = prepaid, DeliveryDate = delivery ?? default, ItemDescription = description,
                IntakeCondition = condition, Note = note });
        }
        return result;
    }

    private DateOnly? ParseFilterDate(string? value, string errorMessage)
    {
        var text = (value ?? string.Empty).Trim();
        if (text.Length == 0) return null;
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, out var d) && d.Year is >= 2000 and <= 2100)
            return d;
        ModelState.AddModelError("", errorMessage); return null;
    }

    private DateOnly? ParseDate(string? value, string label)
    {
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", Invariant, DateTimeStyles.None, out var d) && d.Year is >= 2000 and <= 2100)
            return d;
        ModelState.AddModelError("", label + " không hợp lệ."); return null;
    }

    private static string? NormalizeOptionalText(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    private static bool TryMoney(string? value, out decimal amount) => TypedNumber.TryParse(value, 2, MaxMoney, out amount);

    private static bool ValidMethod(string? method) => method is "Tiền mặt" or "Chuyển khoản";

    private IActionResult StatusResult(string code, ServiceResult r)
    {
        if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (r.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
        TempData[r.Succeeded ? "Success" : "Error"] = r.Succeeded
            ? "Đã cập nhật tình trạng và lưu lịch sử." : r.Message ?? "Không thể cập nhật tình trạng.";
        return RedirectToAction(nameof(Details), new { code });
    }

    private void AddErrors(ServiceResult result)
    {
        if (result.Errors.Count > 0) foreach (var error in result.Errors) ModelState.AddModelError("", error);
        else ModelState.AddModelError("", result.Message ?? "Không thể xử lý dữ liệu. Vui lòng kiểm tra lại.");
    }

    private IActionResult ReadFailure(ServiceResult r)
    {
        if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (r.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
        return StatusCode((int)(r.ErrorCode == ServiceErrorCode.None ? ServiceErrorCode.Conflict : r.ErrorCode), r.Message);
    }
}
