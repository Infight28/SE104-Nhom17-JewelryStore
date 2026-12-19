using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.DTOs.Catalog;

// ===== ĐƠN VỊ TÍNH =====
public record UnitDto(
    int Id,
    string Code,
    string Name,
    bool AllowDecimal,
    bool IsActive,
    bool IsInUse);

public class CreateUnitRequest
{
    [Required(ErrorMessage = "Tên đơn vị tính là bắt buộc.")]
    [MaxLength(50, ErrorMessage = "Tên đơn vị tính tối đa 50 ký tự.")]
    public string Name { get; set; } = string.Empty;

    public bool AllowDecimal { get; set; }
}

public class UpdateUnitRequest
{
    [Required(ErrorMessage = "Tên đơn vị tính là bắt buộc.")]
    [MaxLength(50, ErrorMessage = "Tên đơn vị tính tối đa 50 ký tự.")]
    public string Name { get; set; } = string.Empty;

    public bool AllowDecimal { get; set; }

    public bool IsActive { get; set; } = true;
}

// ===== LOẠI SẢN PHẨM =====
public record ProductTypeDto(
    int Id,
    string Code,
    string Name,
    int UnitId,
    string UnitName,
    bool AllowDecimal,
    decimal ProfitMarginPercent,
    bool IsActive,
    bool IsInUse);

public class CreateProductTypeRequest
{
    [Required(ErrorMessage = "Tên loại sản phẩm là bắt buộc.")]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Đơn vị tính là bắt buộc.")]
    public int UnitId { get; set; }

    [Range(0, 500, ErrorMessage = "Tỷ lệ lợi nhuận phải từ 0% đến 500%.")]
    public decimal ProfitMarginPercent { get; set; }
}

public class UpdateProductTypeRequest
{
    [Required(ErrorMessage = "Tên loại sản phẩm là bắt buộc.")]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Đơn vị tính là bắt buộc.")]
    public int UnitId { get; set; }

    [Range(0, 500, ErrorMessage = "Tỷ lệ lợi nhuận phải từ 0% đến 500%.")]
    public decimal ProfitMarginPercent { get; set; }

    public bool IsActive { get; set; } = true;
}

// ===== SẢN PHẨM =====
public record ProductDto(
    int Id,
    string Code,
    string Name,
    int ProductTypeId,
    string ProductTypeCode,
    string ProductTypeName,
    string UnitName,
    bool AllowDecimal,
    decimal ProfitMarginPercent,
    decimal PurchasePrice,
    decimal SellingPrice,
    decimal OpeningStock,
    decimal CurrentStock,
    string? Material,
    string? GoldPurity,
    string? WeightDescription,
    string? WarrantyPolicy,
    string? Description,
    string? ImageKey,
    bool IsActive,
    bool HasTransactions);

public class ProductFilterRequest
{
    public string? Keyword { get; set; }
    public int? ProductTypeId { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateProductRequest
{
    [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Loại sản phẩm là bắt buộc.")]
    public int ProductTypeId { get; set; }

    [Range(1, double.MaxValue, ErrorMessage = "Đơn giá mua phải lớn hơn 0.")]
    public decimal PurchasePrice { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Tồn đầu kỳ không được âm.")]
    public decimal OpeningStock { get; set; }

    [MaxLength(120)]
    public string? Material { get; set; }

    [MaxLength(80)]
    public string? GoldPurity { get; set; }

    [MaxLength(80)]
    public string? WeightDescription { get; set; }

    [MaxLength(300)]
    public string? WarrantyPolicy { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(120)]
    public string? ImageKey { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateProductRequest
{
    [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Loại sản phẩm là bắt buộc.")]
    public int ProductTypeId { get; set; }

    [Range(1, double.MaxValue, ErrorMessage = "Đơn giá mua phải lớn hơn 0.")]
    public decimal PurchasePrice { get; set; }

    [MaxLength(120)]
    public string? Material { get; set; }

    [MaxLength(80)]
    public string? GoldPurity { get; set; }

    [MaxLength(80)]
    public string? WeightDescription { get; set; }

    [MaxLength(300)]
    public string? WarrantyPolicy { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(120)]
    public string? ImageKey { get; set; }

    public bool IsActive { get; set; } = true;
}

// ===== NHÀ CUNG CẤP =====
public record SupplierDto(
    int Id,
    string Code,
    string Name,
    string? Address,
    string Phone,
    bool IsActive,
    bool HasTransactions);

public class SupplierFilterRequest
{
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateSupplierRequest
{
    [Required(ErrorMessage = "Tên nhà cung cấp là bắt buộc.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Số điện thoại nhà cung cấp là bắt buộc.")]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class UpdateSupplierRequest
{
    [Required(ErrorMessage = "Tên nhà cung cấp là bắt buộc.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Số điện thoại nhà cung cấp là bắt buộc.")]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

// ===== KHÁCH HÀNG =====
public record CustomerDto(
    int Id,
    string Code,
    string Name,
    string? Phone,
    string? Address,
    string? Notes,
    bool IsActive,
    int SaleCount,
    decimal TotalApprovedPurchases,
    DateOnly? LastPurchaseDate,
    bool HasTransactions);

public record CustomerSaleHistoryItemDto(
    int SaleReceiptId,
    string VoucherCode,
    DateOnly ReceiptDate,
    string CreatedByName,
    decimal TotalAmount,
    string Status,
    string StatusLabel);

public record CustomerHistoryDto(
    CustomerDto Customer,
    IReadOnlyList<CustomerSaleHistoryItemDto> Sales);

public class CustomerFilterRequest
{
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateCustomerRequest
{
    [Required(ErrorMessage = "Tên khách hàng là bắt buộc.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateCustomerRequest
{
    [Required(ErrorMessage = "Tên khách hàng là bắt buộc.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}
