using System.Globalization;
using System.Security.Claims;
using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Purchases;
using JewelryStore.Web.Services.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("transactions/{kind}")]
public sealed class VoucherPagesController(IPurchaseService purchases, ISaleService sales,
    IProductService products, ISupplierService suppliers, IClock clock, IPeriodLockChecker periodLock) : Controller
{
    private const decimal MaxMoney = 99999999999999999.99m;
    private const decimal MaxQuantity = 999999999999999.999m;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");
    private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private static bool Known(string kind) => kind is "purchases" or "sales";
    private bool MayCreate(string kind) => User.HasRight(kind == "purchases" ? StoreRights.Purchase : StoreRights.Sale);
    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", Invariant);
    private static string QtyInput(decimal value) => value.ToString("0.###", Vn);
    private static string PriceInput(decimal value) => value.ToString("0.##", Invariant);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromRoute] string kind, [FromQuery] string? q, [FromQuery] string? status,
        [FromQuery] string? from, [FromQuery] string? to, [FromQuery] string? minimumTotal, [FromQuery] string? supplierId,
        [FromQuery] string? paymentMethod, CancellationToken ct)
    {
        if (!Known(kind)) return NotFound();
        var keyword = (q ?? "").Trim();
        var state = (status ?? "").Trim();
        var fromText = (from ?? "").Trim();
        var toText = (to ?? "").Trim();
        var hideCost = kind == "purchases" && User.HidesCost();
        // Lọc theo tổng tiền cũng làm lộ giá mua nên bỏ qua với nhân viên bán hàng.
        var minText = hideCost ? "" : (minimumTotal ?? "").Trim();
        var supplierCode = (supplierId ?? "").Trim();
        var payment = (paymentMethod ?? "").Trim();
        var page = new VoucherIndexPage(kind, keyword, state, fromText, toText, minText, MayCreate(kind), [], [])
        { SupplierId = supplierCode, PaymentMethod = payment, HideCost = hideCost };
        if (kind == "purchases" && supplierCode.Length > 20) ModelState.AddModelError("", "Mã nhà cung cấp tối đa 20 ký tự.");
        if (kind == "sales" && payment is not ("" or "Cash" or "BankTransfer")) ModelState.AddModelError("", "Phương thức thanh toán không hợp lệ.");
        var fromDate = ParseDate(fromText, "Từ ngày");
        var toDate = ParseDate(toText, "Đến ngày");
        decimal? min = null;
        if (minText.Length > 0)
        {
            if (TryAmount(minText, 2, MaxMoney, out var v)) min = v;
            else ModelState.AddModelError("", "Tổng tiền tối thiểu không hợp lệ.");
        }
        if (kind == "purchases" && state is not ("" or "Chờ duyệt" or "Đã duyệt" or "Từ chối"))
            ModelState.AddModelError("", "Trạng thái phiếu mua không hợp lệ.");
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            ModelState.AddModelError("", "Từ ngày không được lớn hơn Đến ngày.");
        if (!ModelState.IsValid) return View(page);
        if (kind == "purchases")
        {
            var r = await purchases.SearchAsync(new PurchaseFilterRequest { Keyword = keyword, Status = state, SupplierId = supplierCode,
                FromDate = fromDate, ToDate = toDate, MinTotal = min }, ct);
            if (!r.Succeeded) { if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid(); AddErrors(r); return View(page); }
            return View(page with { Purchases = r.Data! });
        }
        else
        {
            var r = await sales.SearchAsync(new SaleFilterRequest { Keyword = keyword, FromDate = fromDate,
                ToDate = toDate, MinTotal = min }, ct);
            if (!r.Succeeded) { if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid(); AddErrors(r); return View(page); }
            return View(page with { Sales = r.Data!.Where(v => payment.Length == 0 || v.PaymentMethod.ToString() == payment).ToArray() });
        }
    }

    [HttpGet("{code}/details")]
    public async Task<IActionResult> Details([FromRoute] string kind, [FromRoute] string code,
        [FromServices] ApplicationDbContext db, CancellationToken ct)
    {
        if (!Known(kind)) return NotFound();
        if (kind == "purchases")
        {
            var r = await purchases.GetByIdAsync(code, ct);
            if (!r.Succeeded || r.Data is null) return ReadFailure(r);
            var p = r.Data;
            var pending = p.Status == "Chờ duyệt";
            var open = pending && await PeriodsOpen(p.ReceiptDate, ct);
            var catalog = await ProductMap(ct);
            var supplier = await suppliers.GetByIdAsync(p.SupplierId, ct);
            string? processedByName = null;
            if (!string.IsNullOrWhiteSpace(p.ProcessedBy))
            {
                processedByName = await db.NguoiDungs.AsNoTracking()
                    .Where(u => u.MaNV == p.ProcessedBy)
                    .Select(u => u.TenNV)
                    .SingleOrDefaultAsync(ct);
            }
            return View(new VoucherDetailPage(kind, p, null, catalog, supplier.Data,
                open && User.HasRight(StoreRights.Purchase) && SameActor(p.CreatedBy),
                open && User.IsInRole(AuthConstants.Manager) && !SameActor(p.CreatedBy))
            {
                ProcessedByName = processedByName,
                PendingBlockedByClosedPeriod = pending && !open,
                HideCost = User.HidesCost()
            });
        }
        var sale = await sales.GetByIdAsync(code, ct);
        if (!sale.Succeeded || sale.Data is null) return ReadFailure(sale);
        var saleCreatorName = await db.NguoiDungs.AsNoTracking()
            .Where(u => u.MaNV == sale.Data.CreatedBy)
            .Select(u => u.TenNV)
            .SingleOrDefaultAsync(ct);
        return View(new VoucherDetailPage(kind, null, sale.Data, await ProductMap(ct), null, false, false)
        {
            SaleCreatedByName = saleCreatorName
        });
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create([FromRoute] string kind, CancellationToken ct)
    {
        if (!Known(kind)) return NotFound();
        if (!MayCreate(kind)) return Forbid();
        if (await periodLock.IsDateLockedAsync(clock.Today, ct))
        {
            TempData["Error"] = "Kỳ kế toán hiện tại đã chốt hoặc khóa; không thể lập phiếu.";
            return RedirectToAction(nameof(Index), new { kind });
        }
        var result = kind == "purchases" ? await purchases.GetNewCodeAsync(ct) : await sales.GetNewCodeAsync(ct);
        if (!result.Succeeded || result.Data is null) return ReadFailure(result);
        return View("Editor", await Editor(kind, false, new VoucherInput { VoucherCode = result.Data,
            ReceiptDate = Iso(clock.Today) }, ct));
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromRoute] string kind, [Bind(Prefix = "Input")] VoucherInput input, CancellationToken ct)
    {
        if (!Known(kind)) return NotFound();
        if (!MayCreate(kind)) return Forbid();
        var date = ParseDate(input.ReceiptDate, "Ngày lập");
        if (date is null || date != clock.Today) ModelState.AddModelError("", "Phiếu mới phải lập trong ngày hiện tại. Hãy mở lại biểu mẫu nếu đã sang ngày mới.");
        var parsed = ParseLines(input, kind == "purchases");
        if (kind == "purchases")
        {
            ValidateSupplier(input);
            if (!ValidationHelpers.IsVoucherCodeValid(input.VoucherCode, "PM")) ModelState.AddModelError("", "Số phiếu mua không hợp lệ.");
            if (ModelState.IsValid)
            {
                try
                {
                    var r = await purchases.CreateAsync(new CreatePurchaseReceiptRequest { VoucherCode = input.VoucherCode ?? "",
                        ReceiptDate = date, SupplierId = input.SupplierId ?? "", Lines = parsed }, ct);
                    if (r.Succeeded) return Saved(kind, r.Data!.VoucherCode, "Đã lưu phiếu mua chờ duyệt; tồn kho chưa thay đổi.");
                    if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
                    AddErrors(r);
                }
                catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex)) { ConflictError(); }
            }
        }
        else
        {
            if (!ValidationHelpers.IsVoucherCodeValid(input.VoucherCode, "PB")) ModelState.AddModelError("", "Số phiếu bán không hợp lệ.");
            if (input.CustomerName?.Trim().Length > 100) ModelState.AddModelError("", "Tên khách hàng tối đa 100 ký tự.");
            if (input.PaymentMethod is not ("Cash" or "BankTransfer")) ModelState.AddModelError("", "Phương thức thanh toán không hợp lệ.");
            if (!TryAmount(input.ReceivedAmount, 2, MaxMoney, out var received)) ModelState.AddModelError("", "Số tiền nhận không hợp lệ.");
            if (ModelState.IsValid)
            {
                try
                {
                    var r = await sales.CreateAsync(new CreateSaleReceiptRequest { VoucherCode = input.VoucherCode ?? "",
                        ReceiptDate = date, CustomerName = input.CustomerName,
                        PaymentMethod = input.PaymentMethod == "Cash" ? PaymentMethod.Cash : PaymentMethod.BankTransfer,
                        ReceivedAmount = received, Lines = parsed.Select(l => new SaleReceiptLineRequest
                        { ProductId = l.ProductId, Quantity = l.Quantity }).ToList() }, ct);
                    if (r.Succeeded) return Saved(kind, r.Data!.VoucherCode, "Đã lưu phiếu bán và cập nhật tồn kho.");
                    if (r.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
                    AddErrors(r);
                }
                catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex)) { ConflictError(); }
            }
        }
        return View("Editor", await Editor(kind, false, input, ct));
    }

    [RequireRight(StoreRights.Purchase)]
    [HttpGet("{code}/edit")]
    public async Task<IActionResult> Edit([FromRoute] string kind, [FromRoute] string code, CancellationToken ct)
    {
        if (kind != "purchases") return NotFound();
        var r = await purchases.GetByIdAsync(code, ct);
        if (!r.Succeeded || r.Data is null) return ReadFailure(r);
        var p = r.Data;
        if (!SameActor(p.CreatedBy)) return Forbid();
        if (p.Status != "Chờ duyệt" || !await PeriodsOpen(p.ReceiptDate, ct))
            return EditBlocked(kind, code);
        var input = new VoucherInput { VoucherCode = p.VoucherCode, ReceiptDate = Iso(DateOnly.FromDateTime(p.ReceiptDate)),
            SupplierId = p.SupplierId, Lines = p.Lines.Select(l => new VoucherLineInput { ProductId = l.ProductId,
                Quantity = QtyInput(l.Quantity), UnitPrice = PriceInput(l.UnitPrice) }).ToList() };
        return View("Editor", await Editor(kind, true, input, ct));
    }

    [RequireRight(StoreRights.Purchase)]
    [HttpPost("{code}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] string kind, [FromRoute] string code, [Bind(Prefix = "Input")] VoucherInput input, CancellationToken ct)
    {
        if (kind != "purchases") return NotFound();
        var r = await purchases.GetByIdAsync(code, ct);
        if (!r.Succeeded || r.Data is null) return ReadFailure(r);
        var p = r.Data;
        if (!SameActor(p.CreatedBy)) return Forbid();
        if (p.Status != "Chờ duyệt" || !await PeriodsOpen(p.ReceiptDate, ct)) return EditBlocked(kind, code);
        // The route is authoritative; editing never changes the receipt ID or date.
        input.VoucherCode = p.VoucherCode;
        input.ReceiptDate = Iso(DateOnly.FromDateTime(p.ReceiptDate));
        ValidateSupplier(input);
        var lines = ParseLines(input, true);
        if (ModelState.IsValid)
        {
            try
            {
                var saved = await purchases.UpdateAsync(code, new UpdatePurchaseReceiptRequest { SupplierId = input.SupplierId ?? "",
                    Lines = lines }, ct);
                if (saved.Succeeded) return Saved(kind, code, "Đã cập nhật phiếu mua chờ duyệt.");
                if (saved.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
                AddErrors(saved);
            }
            catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex)) { ConflictError(); }
        }
        return View("Editor", await Editor(kind, true, input, ct));
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpPost("{code}/approve")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve([FromRoute] string kind, [FromRoute] string code, CancellationToken ct)
    {
        if (kind != "purchases") return NotFound();
        try
        {
            var result = await purchases.ApproveAsync(code, ct);
            return Processed(kind, code, result, "Đã duyệt phiếu mua và cập nhật tồn kho, giá mua.");
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        { TempData["Error"] = "Dữ liệu đang được cập nhật; hãy tải lại phiếu và kiểm tra."; return RedirectToAction(nameof(Details), new { kind, code }); }
    }

    [Authorize(Roles = AuthConstants.Manager)]
    [HttpPost("{code}/reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject([FromRoute] string kind, [FromRoute] string code, [FromForm] string? reason, CancellationToken ct)
    {
        if (kind != "purchases") return NotFound();
        try
        {
            var result = await purchases.RejectAsync(code, new RejectPurchaseRequest { Reason = reason ?? "" }, ct);
            return Processed(kind, code, result, "Đã từ chối phiếu mua; tồn kho không thay đổi.");
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        { TempData["Error"] = "Dữ liệu đang được cập nhật; hãy tải lại phiếu và kiểm tra."; return RedirectToAction(nameof(Details), new { kind, code }); }
    }

    private IActionResult Processed(string kind, string code, ServiceResult result, string message)
    {
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (result.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? message : result.Message ?? "Không thể xử lý phiếu.";
        return RedirectToAction(nameof(Details), new { kind, code });
    }
    private IActionResult Saved(string kind, string code, string message)
    { TempData["Success"] = message; return RedirectToAction(nameof(Details), new { kind, code }); }
    private IActionResult EditBlocked(string kind, string code)
    { TempData["Error"] = "Chỉ được sửa phiếu mua chờ duyệt khi các kỳ liên quan còn mở."; return RedirectToAction(nameof(Details), new { kind, code }); }
    private bool SameActor(string id) => string.Equals(id, ActorId, StringComparison.OrdinalIgnoreCase);
    private async Task<bool> PeriodsOpen(DateTime receipt, CancellationToken ct) =>
        !await periodLock.IsDateLockedAsync(DateOnly.FromDateTime(receipt), ct) && !await periodLock.IsDateLockedAsync(clock.Today, ct);
    private async Task<IReadOnlyDictionary<string, ProductDto>> ProductMap(CancellationToken ct) =>
        (await products.SearchAsync(null, ct)).ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
    private async Task<VoucherEditorPage> Editor(string kind, bool edit, VoucherInput input, CancellationToken ct)
    {
        input.Lines ??= [];
        if (input.Lines.Count == 0) input.Lines.Add(new());
        var selected = input.Lines.Select(x => x.ProductId ?? "").ToHashSet(StringComparer.OrdinalIgnoreCase);
        var items = (await products.SearchAsync(null, ct)).Where(p => p.IsActive || selected.Contains(p.Id)).ToArray();
        var partners = kind == "purchases" ? (await suppliers.SearchAsync(null, ct)).Where(s => s.IsActive || s.Id == input.SupplierId).ToArray() : Array.Empty<SupplierDto>();
        return new(kind, edit, input, items, partners);
    }
    private DateOnly? ParseDate(string? text, string label)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, out var d) && d.Year is >= 2000 and <= 2100) return d;
        ModelState.AddModelError("", label + " không hợp lệ."); return null;
    }
    private static bool TryAmount(string? input, int scale, decimal max, out decimal amount) =>
        TypedNumber.TryParse(input, scale, max, out amount);
    private void ValidateSupplier(VoucherInput input)
    { if (string.IsNullOrWhiteSpace(input.SupplierId) || input.SupplierId.Length > 20) ModelState.AddModelError("", "Vui lòng chọn nhà cung cấp hợp lệ."); }
    private List<PurchaseReceiptLineRequest> ParseLines(VoucherInput input, bool purchase)
    {
        var result = new List<PurchaseReceiptLineRequest>();
        if (input.Lines is null || input.Lines.Count == 0) { ModelState.AddModelError("", "Phiếu cần ít nhất một dòng sản phẩm."); return result; }
        for (var i = 0; i < input.Lines.Count; i++)
        {
            var l = input.Lines[i];
            var id = (l.ProductId ?? "").Trim();
            if (id.Length is 0 or > 20) ModelState.AddModelError("", $"Dòng {i + 1}: chọn sản phẩm hợp lệ.");
            if (!TryAmount(l.Quantity, 3, MaxQuantity, out var qty) || qty <= 0)
                ModelState.AddModelError("", $"Dòng {i + 1}: số lượng phải dương, tối đa 3 chữ số thập phân (viết 1500 hoặc 1,5; không viết 1.500).");
            decimal price = 0;
            if (purchase && (!TryAmount(l.UnitPrice, 2, MaxMoney, out price) || price <= 0))
                ModelState.AddModelError("", $"Dòng {i + 1}: đơn giá mua phải dương, tối đa 2 chữ số thập phân (gõ 100000 hoặc 100.000 đều được).");
            result.Add(new PurchaseReceiptLineRequest { ProductId = id, Quantity = qty, UnitPrice = price });
        }
        return result;
    }
    private void AddErrors(ServiceResult result)
    {
        if (result.Errors.Count > 0) foreach (var error in result.Errors) ModelState.AddModelError("", error);
        else ModelState.AddModelError("", result.Message ?? "Chưa thể xử lý dữ liệu. Vui lòng thử lại.");
    }
    private void ConflictError() => ModelState.AddModelError("", "Dữ liệu đang được cập nhật; hãy kiểm tra lại rồi gửi lại cùng số phiếu.");
    private IActionResult ReadFailure(ServiceResult result)
    {
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (result.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
        return StatusCode((int)(result.ErrorCode == ServiceErrorCode.None ? ServiceErrorCode.Conflict : result.ErrorCode), result.Message);
    }
}
