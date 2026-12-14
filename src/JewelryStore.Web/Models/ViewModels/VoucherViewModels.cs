using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.ViewModels;

// ==================== PHIẾU MUA HÀNG ====================
public sealed class PurchaseLineInputVm
{
    public string ProductId { get; set; } = "";
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
}

public sealed class PurchaseDetailLineVm
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string UnitName { get; set; } = "";
    public bool AllowDecimal { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Math.Round(Quantity * UnitPrice, 0, MidpointRounding.AwayFromZero);
}

public sealed class PurchaseSummaryVm
{
    public string VoucherId { get; set; } = "";
    public string VoucherDate { get; set; } = "";
    public string SupplierId { get; set; } = "";
    public string SupplierName { get; set; } = "";
    public string SupplierPhone { get; set; } = "";
    public string CreatorId { get; set; } = "";
    public string CreatorName { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "";
    public string? ApproverName { get; set; }
    public string? ApprovedAt { get; set; }
    public string? NoteReason { get; set; }
    public int LineCount { get; set; }
}

public sealed class PurchaseIndexViewModel
{
    public string Query { get; set; } = "";
    public string SupplierFilter { get; set; } = "";
    public string StatusFilter { get; set; } = "";
    public string FromDate { get; set; } = "";
    public string ToDate { get; set; } = "";
    public bool CanCreate { get; set; }
    public List<PurchaseSummaryVm> Purchases { get; set; } = new();
    public List<SupplierItemVm> Suppliers { get; set; } = new();
}

public sealed class PurchaseUpsertViewModel
{
    public bool IsEdit { get; set; }
    public string VoucherId { get; set; } = "";

    [Required(ErrorMessage = "Ngày lập phiếu là bắt buộc.")]
    [Display(Name = "Ngày lập phiếu")]
    public string VoucherDate { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp.")]
    [Display(Name = "Nhà cung cấp")]
    public string SupplierId { get; set; } = "";

    public List<PurchaseLineInputVm> Items { get; set; } = new();
    public List<SupplierItemVm> Suppliers { get; set; } = new();
    public List<ProductItemVm> Products { get; set; } = new();
}

public sealed class PurchaseDetailViewModel
{
    public PurchaseSummaryVm Voucher { get; set; } = new();
    public string SupplierAddress { get; set; } = "";
    public StoreSettingsVm Store { get; set; } = new();
    public List<PurchaseDetailLineVm> Lines { get; set; } = new();
    public bool IsPeriodLocked { get; set; }
    public bool CanEdit { get; set; }
    public bool CanCancel { get; set; }
    public bool CanApprove { get; set; }
}

// ==================== PHIẾU BÁN HÀNG ====================
public sealed class SaleLineInputVm
{
    public string ProductId { get; set; } = "";
    public decimal Quantity { get; set; } = 1m;
}

public sealed class SaleDetailLineVm
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string UnitName { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Math.Round(Quantity * UnitPrice, 0, MidpointRounding.AwayFromZero);
}

public sealed class SaleSummaryVm
{
    public string VoucherId { get; set; } = "";
    public string VoucherDate { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string PaymentMethod { get; set; } = "Tiền mặt";
    public decimal TotalAmount { get; set; }
    public decimal AmountReceived { get; set; }
    public decimal ChangeAmount { get; set; }
    public string CreatorId { get; set; } = "";
    public string CreatorName { get; set; } = "";
    public string Status { get; set; } = "";
    public string? ApproverName { get; set; }
    public string? ApprovedAt { get; set; }
    public string? NoteReason { get; set; }
    public int LineCount { get; set; }
}

public sealed class SaleIndexViewModel
{
    public string Query { get; set; } = "";
    public string StatusFilter { get; set; } = "";
    public string FromDate { get; set; } = "";
    public string ToDate { get; set; } = "";
    public bool CanCreate { get; set; }
    public List<SaleSummaryVm> Sales { get; set; } = new();
}

public sealed class SaleUpsertViewModel
{
    public bool IsEdit { get; set; }
    public string VoucherId { get; set; } = "";

    [Required(ErrorMessage = "Ngày lập phiếu là bắt buộc.")]
    [Display(Name = "Ngày lập phiếu")]
    public string VoucherDate { get; set; } = "";

    [Required(ErrorMessage = "Tên khách hàng là bắt buộc.")]
    [Display(Name = "Tên khách hàng")]
    public string CustomerName { get; set; } = "";

    [Required(ErrorMessage = "Số điện thoại khách hàng là bắt buộc.")]
    [Display(Name = "Số điện thoại")]
    public string CustomerPhone { get; set; } = "";

    [Required(ErrorMessage = "Phương thức thanh toán là bắt buộc.")]
    [Display(Name = "Phương thức thanh toán")]
    public string PaymentMethod { get; set; } = "Tiền mặt";

    [Display(Name = "Số tiền khách đưa (VNĐ)")]
    public decimal AmountReceived { get; set; }

    public decimal LowStockThreshold { get; set; } = 2m;
    public List<SaleLineInputVm> Items { get; set; } = new();
    public List<ProductItemVm> Products { get; set; } = new();
    public Dictionary<string, decimal> AvailableStockMap { get; set; } = new();
    public List<CustomerSummaryVm> Customers { get; set; } = new();
}

public sealed class SaleDetailViewModel
{
    public SaleSummaryVm Voucher { get; set; } = new();
    public StoreSettingsVm Store { get; set; } = new();
    public List<SaleDetailLineVm> Lines { get; set; } = new();
    public bool IsPeriodLocked { get; set; }
    public bool CanEdit { get; set; }
    public bool CanCancel { get; set; }
    public bool CanApprove { get; set; }
}

// ==================== PHIẾU DỊCH VỤ ====================
public sealed class ServiceLineInputVm
{
    public string ServiceTypeId { get; set; } = "";
    public decimal ExtraCost { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal PrepaidAmount { get; set; }
    public string DeliveryDate { get; set; } = "";
}

public sealed class ServiceDetailLineVm
{
    public int LineId { get; set; }
    public string ServiceTypeId { get; set; } = "";
    public string ServiceTypeName { get; set; } = "";
    public decimal BaseUnitPrice { get; set; }
    public decimal ExtraCost { get; set; }
    public decimal CalculatedUnitPrice => BaseUnitPrice + ExtraCost;
    public int Quantity { get; set; }
    public decimal LineTotal => CalculatedUnitPrice * Quantity;
    public decimal PrepaidAmount { get; set; }
    public decimal RemainingAmount => Math.Max(0, LineTotal - PrepaidAmount);
    public string DeliveryDate { get; set; } = "";
    public string LineStatus { get; set; } = "Chưa giao";
}

public sealed class ServiceSummaryVm
{
    public string VoucherId { get; set; } = "";
    public string VoucherDate { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public decimal TotalPrepaid { get; set; }
    public decimal TotalRemaining { get; set; }
    public string ProgressStatus { get; set; } = "Chưa hoàn thành";
    public string ApprovalStatus { get; set; } = "Chờ duyệt";
    public string CreatorId { get; set; } = "";
    public string CreatorName { get; set; } = "";
    public string? ApproverName { get; set; }
    public string? ApprovedAt { get; set; }
    public string? NoteReason { get; set; }
    public int LineCount { get; set; }
}

public sealed class ServiceIndexViewModel
{
    public string Query { get; set; } = "";
    public string ApprovalFilter { get; set; } = "";
    public string ProgressFilter { get; set; } = "";
    public string FromDate { get; set; } = "";
    public string ToDate { get; set; } = "";
    public bool CanCreate { get; set; }
    public List<ServiceSummaryVm> Services { get; set; } = new();
}

public sealed class ServiceUpsertViewModel
{
    public bool IsEdit { get; set; }
    public string VoucherId { get; set; } = "";

    [Required(ErrorMessage = "Ngày lập phiếu là bắt buộc.")]
    [Display(Name = "Ngày lập phiếu")]
    public string VoucherDate { get; set; } = "";

    [Required(ErrorMessage = "Tên khách hàng là bắt buộc.")]
    [Display(Name = "Tên khách hàng")]
    public string CustomerName { get; set; } = "";

    [Required(ErrorMessage = "Số điện thoại khách hàng là bắt buộc.")]
    [Display(Name = "Số điện thoại")]
    public string CustomerPhone { get; set; } = "";

    public decimal MinPrepayPercent { get; set; } = 50m;
    public List<ServiceLineInputVm> Items { get; set; } = new();
    public List<ServiceTypeItemVm> ServiceTypes { get; set; } = new();
    public List<CustomerSummaryVm> Customers { get; set; } = new();
}

public sealed class ServiceDetailViewModel
{
    public ServiceSummaryVm Voucher { get; set; } = new();
    public StoreSettingsVm Store { get; set; } = new();
    public List<ServiceDetailLineVm> Lines { get; set; } = new();
    public bool IsPeriodLocked { get; set; }
    public bool CanEdit { get; set; }
    public bool CanCancel { get; set; }
    public bool CanApprove { get; set; }
    public bool CanProcessService { get; set; }
}

public sealed class ServiceStatusBoardItemVm
{
    public string VoucherId { get; set; } = "";
    public string VoucherDate { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string ApprovalStatus { get; set; } = "";
    public string ProgressStatus { get; set; } = "";
    public int LineId { get; set; }
    public string ServiceTypeName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public decimal PrepaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public string DeliveryDate { get; set; } = "";
    public string LineStatus { get; set; } = "";
    public bool CanDeliver { get; set; }
}

public sealed class ServiceStatusBoardViewModel
{
    public string Query { get; set; } = "";
    public string LineStatusFilter { get; set; } = "";
    public bool CanProcessService { get; set; }
    public List<ServiceStatusBoardItemVm> Rows { get; set; } = new();
}

// ==================== PHIẾU KIỂM KÊ KHO ====================
public sealed class StocktakeLineInputVm
{
    public string ProductId { get; set; } = "";
    public decimal ActualQuantity { get; set; }
    public string Reason { get; set; } = "";
}

public sealed class StocktakeDetailLineVm
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string UnitName { get; set; } = "";
    public bool AllowDecimal { get; set; }
    public decimal SystemQuantity { get; set; }
    public decimal ActualQuantity { get; set; }
    public decimal Difference => Math.Round(ActualQuantity - SystemQuantity, 3, MidpointRounding.AwayFromZero);
    public string Reason { get; set; } = "";
}

public sealed class StocktakeSummaryVm
{
    public string VoucherId { get; set; } = "";
    public string StocktakeDate { get; set; } = "";
    public string CreatorId { get; set; } = "";
    public string CreatorName { get; set; } = "";
    public string Note { get; set; } = "";
    public string Status { get; set; } = "";
    public string? ApproverName { get; set; }
    public string? ApprovedAt { get; set; }
    public string? RejectReason { get; set; }
    public int TotalItems { get; set; }
    public int DiffCount { get; set; }
}

public sealed class StocktakeIndexViewModel
{
    public string Query { get; set; } = "";
    public string StatusFilter { get; set; } = "";
    public bool CanCreate { get; set; }
    public List<StocktakeSummaryVm> Stocktakes { get; set; } = new();
}

public sealed class StocktakeCreateViewModel
{
    [Required(ErrorMessage = "Ngày kiểm kê là bắt buộc.")]
    [Display(Name = "Ngày kiểm kê")]
    public string StocktakeDate { get; set; } = "";

    [Display(Name = "Ghi chú đợt kiểm kê")]
    public string Note { get; set; } = "";

    public bool IsPeriodLocked { get; set; }
    public List<StocktakeDetailLineVm> Lines { get; set; } = new();
}

public sealed class StocktakeDetailViewModel
{
    public StocktakeSummaryVm Voucher { get; set; } = new();
    public StoreSettingsVm Store { get; set; } = new();
    public List<StocktakeDetailLineVm> Lines { get; set; } = new();
    public bool IsPeriodLocked { get; set; }
    public bool CanApprove { get; set; }
}

public sealed class StockAsOfItemDto
{
    public string ProductId { get; set; } = "";
    public decimal StockAsOfDate { get; set; }
    public string StockText { get; set; } = "0";
}
