using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.Entities;

public class Unit
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// True cho các đơn vị như Chỉ, Lượng, Gram, Carat; False cho Chiếc, Cặp, Viên.
    /// </summary>
    public bool AllowDecimal { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<ProductType> ProductTypes { get; set; } = new List<ProductType>();
}

public class ProductType
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    public int UnitId { get; set; }

    public Unit Unit { get; set; } = null!;

    /// <summary>
    /// Phần trăm lợi nhuận dùng tính giá bán = Giá mua * (1 + ProfitMarginPercent / 100).
    /// </summary>
    public decimal ProfitMarginPercent { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public int ProductTypeId { get; set; }

    public ProductType ProductType { get; set; } = null!;

    public decimal PurchasePrice { get; set; }

    public decimal OpeningStock { get; set; }

    public decimal CurrentStock { get; set; }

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

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Token chống ghi đè tồn kho đồng thời (Optimistic Concurrency).
    /// </summary>
    public int ConcurrencyVersion { get; set; } = 1;

    public ICollection<PurchaseReceiptLine> PurchaseLines { get; set; } = new List<PurchaseReceiptLine>();

    public ICollection<SaleReceiptLine> SaleLines { get; set; } = new List<SaleReceiptLine>();

    public ICollection<StockLedgerEntry> StockLedgerEntries { get; set; } = new List<StockLedgerEntry>();
}

public class Supplier
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Address { get; set; }

    [Required, MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(15)]
    public string NormalizedPhone { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<PurchaseReceipt> PurchaseReceipts { get; set; } = new List<PurchaseReceipt>();
}

public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(15)]
    public string? NormalizedPhone { get; set; }

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<SaleReceipt> SaleReceipts { get; set; } = new List<SaleReceipt>();
}
