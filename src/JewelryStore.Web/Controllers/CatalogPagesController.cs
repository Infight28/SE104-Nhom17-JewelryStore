using System.Globalization;
using System.Text.RegularExpressions;
using JewelryStore.Web.Controllers.Common;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace JewelryStore.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("catalog")]
public sealed class CatalogPagesController(IUnitService units, IProductTypeService types,
    IProductService products, ISupplierService suppliers, IServiceCatalogService services,
    IInventoryService inventory) : Controller
{
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly Regex PlainDecimalRegex = new(@"^[0-9]+([.,][0-9]+)?$", RegexOptions.Compiled);
    private const decimal MaxMoney = 99999999999999999.99m;
    private const decimal MaxProfitPercent = 99999.9999m;

    private static string? Label(string kind) => kind switch
    {
        "products" => "Sản phẩm", "types" => "Loại sản phẩm", "units" => "Đơn vị tính",
        "suppliers" => "Nhà cung cấp", "services" => "Dịch vụ", _ => null
    };
    private static bool HasStatus(string kind) => kind is "products" or "suppliers" or "services";
    private static int NameLimit(string kind) => kind switch { "units" => 50, "types" => 100, _ => 150 };
    private static string Money(decimal value) => value.ToString("N2", Vn);
    private static string Qty(decimal value) => value.ToString("#,0.###", Vn);
    private static string Percent(decimal value) => (value * 100m).ToString("0.####", Vn) + "%";
    private static string Number(decimal value) => value.ToString("0.######", CultureInfo.InvariantCulture);
    private static bool Matches(string id, string name, string query) => id.Contains(query, StringComparison.OrdinalIgnoreCase)
        || name.Contains(query, StringComparison.OrdinalIgnoreCase);
    private static CatalogPageRow Row(string id, bool canDelete, params string[] cells) => new(id, cells, canDelete);

    private static (string[] Headers, IReadOnlyList<CatalogPageRow> Rows) WithoutColumns(
        string[] headers, IReadOnlyList<CatalogPageRow> rows, params string[] hidden)
    {
        var keep = Enumerable.Range(0, headers.Length).Where(i => !hidden.Contains(headers[i])).ToArray();
        return (keep.Select(i => headers[i]).ToArray(),
            rows.Select(r => r with { Cells = keep.Select(i => r.Cells[i]).ToArray() }).ToArray());
    }

    [HttpGet("{kind?}")]
    public async Task<IActionResult> Index([FromRoute] string kind = "products", [FromQuery] string? q = null,
        [FromQuery] string? status = null, CancellationToken ct = default)
    {
        var label = Label(kind);
        if (label is null) return NotFound();
        var query = (q ?? "").Trim();
        var state = status is "active" or "inactive" ? status : "all";
        bool? active = state == "active" ? true : state == "inactive" ? false : null;
        IReadOnlyList<CatalogPageRow> rows;
        string[] headers;
        var hideCost = User.HidesCost();
        switch (kind)
        {
            case "products":
                headers = ["Mã SP", "Tên sản phẩm", "Loại sản phẩm", "ĐVT", "Giá mua (đ)", "Lợi nhuận", "Giá bán (đ)", "Tồn hiện tại", "Tình trạng"];
                rows = (await products.SearchAsync(new ProductFilterRequest { Keyword = query, IsActive = active }, ct))
                    .Select(p => Row(p.Id, !p.HasTransactions && p.CurrentStock == 0m, p.Code, p.Name,
                        p.ProductTypeName, p.UnitName, Money(p.PurchasePrice), Percent(p.ProfitRate), Money(p.SellingPrice),
                        Qty(p.CurrentStock), p.IsActive ? "Đang kinh doanh" : "Ngừng kinh doanh")).ToArray();
                if (hideCost) (headers, rows) = WithoutColumns(headers, rows, "Giá mua (đ)", "Lợi nhuận");
                break;
            case "types":
                headers = ["Mã loại", "Tên loại sản phẩm", "Đơn vị tính", "Tỷ lệ lợi nhuận", "Đang được sử dụng"];
                rows = (await types.GetAllAsync(ct)).Where(p => Matches(p.Id, p.Name, query))
                    .Select(p => Row(p.Id, !p.IsInUse, p.Code, p.Name, p.UnitName, Percent(p.ProfitRate), p.IsInUse ? "Có" : "Không")).ToArray();
                if (hideCost) (headers, rows) = WithoutColumns(headers, rows, "Tỷ lệ lợi nhuận");
                break;
            case "units":
                headers = ["Mã ĐVT", "Tên đơn vị tính", "Cho phép số lượng lẻ", "Đang được sử dụng"];
                rows = (await units.GetAllAsync(ct)).Where(p => Matches(p.Id, p.Name, query))
                    .Select(p => Row(p.Id, !p.IsInUse, p.Code, p.Name, p.AllowDecimal ? "Có" : "Không", p.IsInUse ? "Có" : "Không")).ToArray();
                break;
            case "suppliers":
                headers = ["Mã NCC", "Tên nhà cung cấp", "Địa chỉ", "Số điện thoại", "Tình trạng"];
                rows = (await suppliers.SearchAsync(new SupplierFilterRequest { Keyword = query, IsActive = active }, ct))
                    .Select(p => Row(p.Id, !p.HasTransactions, p.Code, p.Name, p.Address ?? "—", p.Phone ?? "—",
                        p.IsActive ? "Đang hợp tác" : "Ngừng hợp tác")).ToArray();
                break;
            default:
                headers = ["Mã DV", "Tên dịch vụ", "Đơn giá cơ bản (đ)", "Tình trạng"];
                var result = await services.SearchAsync(new ServiceTypeFilterRequest { Keyword = query, IsActive = active }, ct);
                if (!result.Succeeded) return ReadFailure(result);
                rows = result.Data!.Select(p => Row(p.Id, !p.IsInUse, p.Id, p.Name, Money(p.BasicPrice),
                    p.IsActive ? "Đang hoạt động" : "Ngừng hoạt động")).ToArray();
                break;
        }
        return View(new CatalogPageViewModel(kind, label, query, state, HasStatus(kind),
            User.HasRight(StoreRights.Catalog), headers, rows));
    }

    [HttpGet("/stock-lookup")]
    public async Task<IActionResult> StockLookup([FromQuery] string? q = null, [FromQuery] string? productTypeId = null,
        [FromQuery] string? stockLevel = null, [FromQuery] string? unitId = null,
        [FromQuery] string? status = null, [FromQuery] string? purchasePrice = null,
        [FromQuery] string? profitPercent = null, [FromQuery] string? quantity = null,
        CancellationToken ct = default)
    {
        var query = (q ?? "").Trim();
        var level = stockLevel is "avail" or "zero" ? stockLevel : "all";
        var state = (status ?? "all").Trim();
        if (state == "") state = "all";
        var unit = (unitId ?? "").Trim();
        // Lọc theo giá mua hoặc lợi nhuận cũng làm lộ số liệu nên bỏ qua với nhân viên bán hàng.
        var hideCost = User.HidesCost();
        var priceText = hideCost ? "" : (purchasePrice ?? "").Trim();
        var profitText = hideCost ? "" : (profitPercent ?? "").Trim();
        var quantityText = (quantity ?? "").Trim();
        var productTypes = await types.GetAllAsync(ct);
        var allUnits = await units.GetAllAsync(ct);
        var page = new StockLookupPageViewModel(query, productTypeId, level, productTypes, [])
        { Units = allUnits, UnitId = unit, Status = state, PurchasePrice = priceText, ProfitPercent = profitText, Quantity = quantityText, HideCost = hideCost };
        var price = StockNumber(priceText, 2, MaxMoney, "Đơn giá mua", allowGrouping: true);
        var profit = StockNumber(profitText, 4, MaxProfitPercent, "Tỷ lệ lợi nhuận", allowGrouping: false);
        var amount = StockNumber(quantityText, 3, 999999999999999.999m, "Số lượng tồn", allowGrouping: true);
        if (state is not ("all" or "active" or "inactive")) ModelState.AddModelError("", "Tình trạng sản phẩm không hợp lệ.");
        if (unit.Length > 0 && !allUnits.Any(u => string.Equals(u.Id, unit, StringComparison.OrdinalIgnoreCase))) ModelState.AddModelError("", "Đơn vị tính không hợp lệ.");
        if (!ModelState.IsValid) return View(page);
        var rows = await inventory.SearchStockAsync(new StockFilterRequest
        {
            Keyword = query, ProductTypeId = productTypeId, StockLevel = level == "all" ? null : level,
            IsActive = state == "active" ? true : state == "inactive" ? false : null
        }, ct);
        var map = productTypes.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        return View(page with { Rows = rows.Where(p =>
            (unit.Length == 0 || (map.TryGetValue(p.ProductTypeCode, out var t) && string.Equals(t.UnitId, unit, StringComparison.OrdinalIgnoreCase))) &&
            (!price.HasValue || p.PurchasePrice == price.Value) &&
            (!profit.HasValue || (map.TryGetValue(p.ProductTypeCode, out var pt) && pt.ProfitRate * 100m == profit.Value)) &&
            (!amount.HasValue || p.CurrentStock == amount.Value)).ToArray() });
    }

    private decimal? StockNumber(string text, int scale, decimal max, string label, bool allowGrouping)
    {
        if (text.Length == 0) return null;
        var parsed = allowGrouping
            ? TypedNumber.TryParse(text, scale, max, out var value)
            : TryPlainDecimal(text, scale, max, out value);
        if (parsed) return value;
        ModelState.AddModelError("", $"{label} không hợp lệ. Nhập số không âm, tối đa {scale} chữ số thập phân.");
        return null;
    }

    private static bool TryPlainDecimal(string? input, int scale, decimal max, out decimal value)
    {
        value = 0m;
        var text = (input ?? "").Trim();
        if (text.Length is 0 or > 32 || !PlainDecimalRegex.IsMatch(text)) return false;
        var normalized = text.Replace(',', '.');
        var sep = normalized.IndexOf('.');
        if (sep >= 0 && normalized.Length - sep - 1 > scale) return false;
        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
            && value >= 0m && value.Scale <= scale && value <= max;
    }

    [RequireRight(StoreRights.Catalog)]
    [HttpGet("{kind}/create")]
    public async Task<IActionResult> Create([FromRoute] string kind, CancellationToken ct)
    {
        if (Label(kind) is null) return NotFound();
        return await EditorAsync(kind, null, new CatalogPageInput { Amount = "0" }, false, ct);
    }

    [RequireRight(StoreRights.Catalog)]
    [HttpPost("{kind}/create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromRoute] string kind, [Bind(Prefix = "Input")] CatalogPageInput input, CancellationToken ct)
    {
        if (Label(kind) is null) return NotFound();
        var amount = ValidateInput(kind, input, false);
        if (!ModelState.IsValid) return await EditorAsync(kind, null, input, false, ct);
        ServiceResult result;
        try
        {
            result = kind switch
            {
                "units" => await units.CreateAsync(new CreateUnitRequest { Name = input.Name!, AllowDecimal = input.AllowDecimal }, ct),
                "types" => await types.CreateAsync(new CreateProductTypeRequest { Name = input.Name!, UnitId = input.ReferenceId!, ProfitRate = amount / 100m }, ct),
                "products" => await products.CreateAsync(new CreateProductRequest { Name = input.Name!, ProductTypeId = input.ReferenceId!, PurchasePrice = amount, IsActive = true }, ct),
                "suppliers" => await suppliers.CreateAsync(new CreateSupplierRequest { Name = input.Name!, Address = input.Address, Phone = input.Phone, IsActive = true }, ct),
                _ => await services.CreateAsync(new CreateServiceTypeRequest { Name = input.Name!, BasicPrice = amount }, ct)
            };
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex)) { result = WriteConflict(); }
        if (result.Succeeded) return Saved(kind, result);
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        AddErrors(result);
        return await EditorAsync(kind, null, input, false, ct);
    }

    [RequireRight(StoreRights.Catalog)]
    [HttpGet("{kind}/{id}/edit")]
    public async Task<IActionResult> Edit([FromRoute] string kind, [FromRoute] string id, CancellationToken ct)
    {
        if (Label(kind) is null || !ValidId(id)) return NotFound();
        var loaded = await LoadAsync(kind, id, ct);
        if (!loaded.Succeeded) return ReadFailure(loaded);
        return await EditorAsync(kind, id, loaded.Data!.Input, loaded.Data.PriceLocked, ct);
    }

    [RequireRight(StoreRights.Catalog)]
    [HttpPost("{kind}/{id}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] string kind, [FromRoute] string id,
        [Bind(Prefix = "Input")] CatalogPageInput input, CancellationToken ct)
    {
        if (Label(kind) is null || !ValidId(id)) return NotFound();
        var loaded = await LoadAsync(kind, id, ct);
        if (!loaded.Succeeded) return ReadFailure(loaded);
        var current = loaded.Data!;
        var amount = ValidateInput(kind, input, true);
        if (current.PriceLocked && ModelState.IsValid && amount != decimal.Parse(current.Input.Amount!, CultureInfo.InvariantCulture))
            ModelState.AddModelError("Input.Amount", "Giá mua hiện hành đã được chốt qua giao dịch. Tải lại trang và cập nhật giá qua phiếu mua hợp lệ.");
        if (!ModelState.IsValid) return await EditorAsync(kind, id, input, current.PriceLocked, ct);
        ServiceResult result;
        try
        {
            result = kind switch
            {
                "units" => await units.UpdateAsync(id, new UpdateUnitRequest { Name = input.Name!, AllowDecimal = input.AllowDecimal }, ct),
                "types" => await types.UpdateAsync(id, new UpdateProductTypeRequest { Name = input.Name!, UnitId = input.ReferenceId!, ProfitRate = amount / 100m }, ct),
                "products" => await products.UpdateAsync(id, new UpdateProductRequest { Name = input.Name!, ProductTypeId = input.ReferenceId!, PurchasePrice = amount, IsActive = input.IsActive }, ct),
                "suppliers" => await suppliers.UpdateAsync(id, new UpdateSupplierRequest { Name = input.Name!, Address = input.Address, Phone = input.Phone, IsActive = input.IsActive }, ct),
                _ => await services.UpdateAsync(id, new UpdateServiceTypeRequest { Name = input.Name!, BasicPrice = amount, IsActive = input.IsActive }, ct)
            };
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex)) { result = WriteConflict(); }
        if (result.Succeeded) return Saved(kind, result);
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (result.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
        AddErrors(result);
        return await EditorAsync(kind, id, input, current.PriceLocked, ct);
    }

    [RequireRight(StoreRights.Catalog)]
    [HttpPost("{kind}/{id}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] string kind, [FromRoute] string id, CancellationToken ct)
    {
        if (Label(kind) is null || !ValidId(id)) return NotFound();
        // Backend rechecks current references and stock; a forged POST must not bypass those rules.
        ServiceResult result;
        try
        {
            result = kind switch
            {
                "units" => await units.DeleteAsync(id, ct), "types" => await types.DeleteAsync(id, ct),
                "products" => await products.DeleteAsync(id, ct), "suppliers" => await suppliers.DeleteAsync(id, ct),
                _ => await services.DeleteAsync(id, ct)
            };
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex)) { result = WriteConflict(); }
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (result.Succeeded) return Saved(kind, result);
        TempData["Error"] = result.Message ?? "Không thể xóa dữ liệu.";
        return RedirectToAction(nameof(Index), new { kind });
    }

    private static bool ValidId(string? id) => !string.IsNullOrWhiteSpace(id) && id.Length <= 20;
    private static ServiceResult WriteConflict() => ServiceResult.Conflict("Dữ liệu vừa thay đổi hoặc đang được sử dụng. Vui lòng tải lại và thử lại.");
    private IActionResult ReadFailure(ServiceResult result) => result.ErrorCode switch
    {
        ServiceErrorCode.Forbidden => Forbid(), ServiceErrorCode.NotFound => NotFound(),
        _ => StatusCode((int)result.ErrorCode, result.Message)
    };
    private IActionResult Saved(string kind, ServiceResult result)
    {
        TempData["Success"] = result.Message ?? "Đã lưu dữ liệu thành công.";
        return RedirectToAction(nameof(Index), new { kind });
    }
    private void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error);
        if (result.Errors.Count == 0) ModelState.AddModelError(string.Empty, result.Message ?? "Không thể lưu dữ liệu.");
    }

    private decimal ValidateInput(string kind, CatalogPageInput input, bool isEdit)
    {
        input.Name = input.Name?.Trim();
        input.ReferenceId = input.ReferenceId?.Trim();
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > NameLimit(kind))
            ModelState.AddModelError("Input.Name", $"Tên bắt buộc, tối đa {NameLimit(kind)} ký tự.");
        if ((kind is "products" or "types") && !ValidId(input.ReferenceId))
            ModelState.AddModelError("Input.ReferenceId", "Vui lòng chọn danh mục liên quan.");
        if (kind == "suppliers")
        {
            if (input.Address?.Length > 255) ModelState.AddModelError("Input.Address", "Địa chỉ tối đa 255 ký tự.");
            if (input.Phone?.Length > 20 || !ValidationHelpers.IsValidVietnamPhone(input.Phone, required: false))
                ModelState.AddModelError("Input.Phone", "Số điện thoại không hợp lệ.");
        }
        if (kind == "units")
        {
            if (ModelState.TryGetValue("Input.AllowDecimal", out var allowState) && allowState.Errors.Count > 0)
            {
                allowState.Errors.Clear();
                allowState.Errors.Add("Giá trị cho phép số lượng lẻ không hợp lệ.");
            }
        }
        else
        {
            ModelState.Remove("Input.AllowDecimal");
        }

        if (isEdit && HasStatus(kind))
        {
            if (ModelState.TryGetValue("Input.IsActive", out var activeState) && activeState.Errors.Count > 0)
            {
                activeState.Errors.Clear();
                activeState.Errors.Add("Giá trị tình trạng không hợp lệ.");
            }
        }
        else
        {
            ModelState.Remove("Input.IsActive");
        }

        if (kind is not ("products" or "types" or "services")) return 0m;
        // Tiền (sản phẩm & dịch vụ) dùng chung TypedNumber ("100.000" là một trăm nghìn); tỷ lệ lợi nhuận dùng số thập phân thuần.
        var validAmount = kind == "types"
            ? TryPlainDecimal(input.Amount, 4, MaxProfitPercent, out var amount)
            : TypedNumber.TryParse(input.Amount, 2, MaxMoney, out amount);
        if (!validAmount)
        {
            ModelState.AddModelError("Input.Amount", kind == "types"
                ? "Nhập phần trăm không âm, tối đa 4 chữ số thập phân, trong giới hạn cho phép. Ví dụ 10 cho 10%."
                : "Nhập số tiền không âm, tối đa 2 chữ số thập phân, trong giới hạn cho phép. Gõ 100000 hoặc 100.000 đều được.");
            return 0m;
        }
        return amount;
    }

    private sealed record Loaded(CatalogPageInput Input, bool PriceLocked = false);
    private static ServiceResult<Loaded> Convert<T>(ServiceResult<T> source, Func<T, Loaded> map) => source.Succeeded
        ? ServiceResult<Loaded>.Ok(map(source.Data!))
        : ServiceResult<Loaded>.Fail(source.ErrorCode, source.Errors.ToArray());

    private async Task<ServiceResult<Loaded>> LoadAsync(string kind, string id, CancellationToken ct)
    {
        if (kind == "products")
        {
            var loaded = await products.GetByIdAsync(id, ct);
            if (!loaded.Succeeded || loaded.Data is null)
                return ServiceResult<Loaded>.Fail(loaded.ErrorCode, loaded.Errors.ToArray());
            var priceLocked = await products.IsPurchasePriceLockedAsync(id, ct);
            return ServiceResult<Loaded>.Ok(new(
                new CatalogPageInput
                {
                    Name = loaded.Data.Name,
                    ReferenceId = loaded.Data.ProductTypeId,
                    Amount = Number(loaded.Data.PurchasePrice),
                    IsActive = loaded.Data.IsActive
                },
                priceLocked));
        }
        return kind switch
        {
            "units" => Convert(await units.GetByIdAsync(id, ct), x => new(new CatalogPageInput { Name = x.Name, AllowDecimal = x.AllowDecimal })),
            "types" => Convert(await types.GetByIdAsync(id, ct), x => new(new CatalogPageInput { Name = x.Name, ReferenceId = x.UnitId, Amount = Number(x.ProfitRate * 100m) })),
            "suppliers" => Convert(await suppliers.GetByIdAsync(id, ct), x => new(new CatalogPageInput { Name = x.Name, Address = x.Address, Phone = x.Phone, IsActive = x.IsActive })),
            _ => Convert(await services.GetByIdAsync(id, ct), x => new(new CatalogPageInput { Name = x.Name, Amount = Number(x.BasicPrice), IsActive = x.IsActive }))
        };
    }

    private async Task<IActionResult> EditorAsync(string kind, string? id, CatalogPageInput input, bool priceLocked, CancellationToken ct)
    {
        IReadOnlyList<SelectListItem> refs = [];
        if (kind == "products") refs = (await types.GetAllAsync(ct)).Select(x => new SelectListItem($"{x.Name} ({x.UnitName})", x.Id)).ToArray();
        if (kind == "types") refs = (await units.GetAllAsync(ct)).Select(x => new SelectListItem(x.Name, x.Id)).ToArray();
        return View("Editor", new CatalogPageEditorViewModel
        {
            Kind = kind, Title = Label(kind)!, Id = id, Input = input, PriceLocked = priceLocked,
            References = refs, NameLimit = NameLimit(kind)
        });
    }
}
