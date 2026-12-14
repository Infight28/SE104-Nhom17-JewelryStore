using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.ViewModels;

public sealed class UnitItemVm
{
    public string UnitId { get; set; } = "";
    public string UnitName { get; set; } = "";
    public bool AllowDecimal { get; set; }
    public string Status { get; set; } = "Đang sử dụng";
    public int UsedCount { get; set; }
}

public sealed class UnitFormVm
{
    public string? UnitId { get; set; }

    [Required(ErrorMessage = "Tên đơn vị tính là bắt buộc.")]
    [Display(Name = "Tên đơn vị tính")]
    public string UnitName { get; set; } = "";

    [Display(Name = "Cho phép nhập số thập phân")]
    public bool AllowDecimal { get; set; }
}

public sealed class CategoryItemVm
{
    public string CategoryId { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string UnitId { get; set; } = "";
    public string UnitName { get; set; } = "";
    public bool AllowDecimal { get; set; }
    public decimal ProfitMarginPercent { get; set; }
    public string Status { get; set; } = "Đang hoạt động";
    public int ProductCount { get; set; }
}

public sealed class CategoryFormVm
{
    public string? CategoryId { get; set; }

    [Required(ErrorMessage = "Tên loại sản phẩm là bắt buộc.")]
    [Display(Name = "Tên loại sản phẩm")]
    public string CategoryName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn đơn vị tính.")]
    [Display(Name = "Đơn vị tính")]
    public string UnitId { get; set; } = "";

    [Range(0, 500, ErrorMessage = "Phần trăm lợi nhuận phải từ 0% đến 500%.")]
    [Display(Name = "Phần trăm lợi nhuận (%)")]
    public decimal ProfitMarginPercent { get; set; }
}

public sealed class CategoriesIndexViewModel
{
    public List<CategoryItemVm> Categories { get; set; } = new();
    public List<UnitItemVm> Units { get; set; } = new();
    public CategoryFormVm NewCategory { get; set; } = new();
    public UnitFormVm NewUnit { get; set; } = new();
    public bool CanManageCatalog { get; set; }
}

public sealed class ProductItemVm
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string UnitId { get; set; } = "";
    public string UnitName { get; set; } = "";
    public bool AllowDecimal { get; set; }
    public decimal ProfitMarginPercent { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }
    public decimal StockQuantity { get; set; }
    public string Status { get; set; } = "Đang kinh doanh";
    public string ImageUrl { get; set; } = "/images/hero-showcase.jpg";
    public string Specification { get; set; } = "";
    public string Warranty { get; set; } = "";
    public string Description { get; set; } = "";
    public bool HasTransactions { get; set; }
}

public sealed class ProductsIndexViewModel
{
    public string Query { get; set; } = "";
    public string CategoryFilter { get; set; } = "";
    public string StatusFilter { get; set; } = "";
    public decimal LowStockThreshold { get; set; } = 2m;
    public bool CanManageCatalog { get; set; }
    public List<ProductItemVm> Products { get; set; } = new();
    public List<CategoryItemVm> Categories { get; set; } = new();
}

public sealed class ProductUpsertViewModel
{
    public bool IsEdit { get; set; }

    [Display(Name = "Mã sản phẩm")]
    public string ProductId { get; set; } = "";

    [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
    [Display(Name = "Tên sản phẩm")]
    public string ProductName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn loại sản phẩm.")]
    [Display(Name = "Loại sản phẩm")]
    public string CategoryId { get; set; } = "";

    [Range(1, 100000000000, ErrorMessage = "Đơn giá nhập phải lớn hơn 0.")]
    [Display(Name = "Đơn giá nhập chuẩn (VNĐ)")]
    public decimal PurchasePrice { get; set; }

    [Display(Name = "Hình ảnh sản phẩm")]
    public string ImageUrl { get; set; } = "/images/ring-solitaire.jpg";

    [Display(Name = "Quy cách & chất liệu")]
    public string Specification { get; set; } = "";

    [Display(Name = "Chế độ bảo hành")]
    public string Warranty { get; set; } = "Bảo hành làm sạch & đánh bóng trọn đời";

    [Display(Name = "Mô tả chi tiết")]
    public string Description { get; set; } = "";

    public string Status { get; set; } = "Đang kinh doanh";
    public List<CategoryItemVm> Categories { get; set; } = new();
    public List<string> AvailableImages { get; set; } = new();
}

public sealed class SupplierItemVm
{
    public string SupplierId { get; set; } = "";
    public string SupplierName { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Status { get; set; } = "Đang hợp tác";
    public bool HasTransactions { get; set; }
}

public sealed class SupplierFormVm
{
    public string? SupplierId { get; set; }

    [Required(ErrorMessage = "Tên nhà cung cấp là bắt buộc.")]
    [Display(Name = "Tên nhà cung cấp")]
    public string SupplierName { get; set; } = "";

    [Required(ErrorMessage = "Địa chỉ nhà cung cấp là bắt buộc.")]
    [Display(Name = "Địa chỉ")]
    public string Address { get; set; } = "";

    [Required(ErrorMessage = "Số điện thoại nhà cung cấp là bắt buộc.")]
    [Display(Name = "Số điện thoại")]
    public string Phone { get; set; } = "";
}

public sealed class SuppliersIndexViewModel
{
    public string Query { get; set; } = "";
    public bool CanManageCatalog { get; set; }
    public List<SupplierItemVm> Suppliers { get; set; } = new();
    public SupplierFormVm NewSupplier { get; set; } = new();
}

public sealed class ServiceTypeItemVm
{
    public string ServiceTypeId { get; set; } = "";
    public string ServiceTypeName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public string Status { get; set; } = "Đang hoạt động";
    public bool HasTransactions { get; set; }
}

public sealed class ServiceTypeFormVm
{
    public string? ServiceTypeId { get; set; }

    [Required(ErrorMessage = "Tên loại dịch vụ là bắt buộc.")]
    [Display(Name = "Tên loại dịch vụ")]
    public string ServiceTypeName { get; set; } = "";

    [Range(0, 100000000000, ErrorMessage = "Đơn giá dịch vụ không được âm.")]
    [Display(Name = "Đơn giá dịch vụ (VNĐ)")]
    public decimal UnitPrice { get; set; }
}

public sealed class ServiceTypesIndexViewModel
{
    public bool CanManageCatalog { get; set; }
    public List<ServiceTypeItemVm> ServiceTypes { get; set; } = new();
    public ServiceTypeFormVm NewServiceType { get; set; } = new();
}
