using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.DTOs.Catalog;

public record UnitDto(string Id, string Code, string Name, bool AllowDecimal, bool IsInUse);

public class CreateUnitRequest
{
    [Required, MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public bool AllowDecimal { get; set; }
}

public class UpdateUnitRequest : CreateUnitRequest { }

public record ProductTypeDto(
    string Id,
    string Code,
    string Name,
    string UnitId,
    string UnitName,
    bool AllowDecimal,
    decimal ProfitRate,
    bool IsInUse);

public class CreateProductTypeRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string UnitId { get; set; } = string.Empty;

    /// <summary>Tỷ lệ lưu trong Database: 0.10 tương ứng 10%.</summary>
    [Range(typeof(decimal), "0", "999.999999", ParseLimitsInInvariantCulture = true)]
    public decimal ProfitRate { get; set; }
}

public class UpdateProductTypeRequest : CreateProductTypeRequest { }

public record ProductDto(
    string Id,
    string Code,
    string Name,
    string ProductTypeId,
    string ProductTypeName,
    string UnitName,
    bool AllowDecimal,
    decimal ProfitRate,
    decimal PurchasePrice,
    decimal SellingPrice,
    decimal CurrentStock,
    bool IsActive,
    bool HasTransactions);

public class ProductFilterRequest
{
    public string? Keyword { get; set; }
    public string? ProductTypeId { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateProductRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string ProductTypeId { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "99999999999999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal PurchasePrice { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateProductRequest : CreateProductRequest { }

public record SupplierDto(
    string Id,
    string Code,
    string Name,
    string? Address,
    string? Phone,
    bool IsActive,
    bool HasTransactions);

public class SupplierFilterRequest
{
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateSupplierRequest
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? Address { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    public bool IsActive { get; set; } = true;
}

public class UpdateSupplierRequest : CreateSupplierRequest { }
