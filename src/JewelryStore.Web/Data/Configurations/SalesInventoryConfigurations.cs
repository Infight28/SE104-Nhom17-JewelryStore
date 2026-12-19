using JewelryStore.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JewelryStore.Web.Data.Configurations;

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.ToTable("Units");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(50);

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.Name).IsUnique();
    }
}

public class ProductTypeConfiguration : IEntityTypeConfiguration<ProductType>
{
    public void Configure(EntityTypeBuilder<ProductType> builder)
    {
        builder.ToTable("ProductTypes", t =>
        {
            t.HasCheckConstraint("CK_ProductTypes_ProfitMargin", "[ProfitMarginPercent] >= 0 AND [ProfitMarginPercent] <= 500");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ProfitMarginPercent).HasPrecision(9, 2);

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.Name).IsUnique();

        builder.HasOne(x => x.Unit)
            .WithMany(u => u.ProductTypes)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", t =>
        {
            t.HasCheckConstraint("CK_Products_PurchasePrice_Positive", "[PurchasePrice] > 0");
            t.HasCheckConstraint("CK_Products_OpeningStock_NonNegative", "[OpeningStock] >= 0");
            t.HasCheckConstraint("CK_Products_CurrentStock_NonNegative", "[CurrentStock] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.PurchasePrice).HasPrecision(18, 2);
        builder.Property(x => x.OpeningStock).HasPrecision(18, 3);
        builder.Property(x => x.CurrentStock).HasPrecision(18, 3);
        builder.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.Name).IsUnique();

        builder.HasOne(x => x.ProductType)
            .WithMany(pt => pt.Products)
            .HasForeignKey(x => x.ProductTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Phone).IsRequired().HasMaxLength(20);
        builder.Property(x => x.NormalizedPhone).IsRequired().HasMaxLength(15);

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.NormalizedPhone);
    }
}

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.NormalizedPhone).HasMaxLength(15);

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.NormalizedPhone);
    }
}

public class PurchaseReceiptConfiguration : IEntityTypeConfiguration<PurchaseReceipt>
{
    public void Configure(EntityTypeBuilder<PurchaseReceipt> builder)
    {
        builder.ToTable("PurchaseReceipts", t =>
        {
            t.HasCheckConstraint("CK_PurchaseReceipts_TotalAmount_NonNegative", "[TotalAmount] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.VoucherCode).IsRequired().HasMaxLength(20);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasConversion<int>();

        builder.HasIndex(x => x.VoucherCode).IsUnique();
        builder.HasIndex(x => new { x.ReceiptDate, x.Status });

        builder.HasOne(x => x.Supplier)
            .WithMany(s => s.PurchaseReceipts)
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseReceiptLineConfiguration : IEntityTypeConfiguration<PurchaseReceiptLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReceiptLine> builder)
    {
        builder.ToTable("PurchaseReceiptLines", t =>
        {
            t.HasCheckConstraint("CK_PurchaseReceiptLines_Quantity_Positive", "[Quantity] > 0");
            t.HasCheckConstraint("CK_PurchaseReceiptLines_UnitPrice_Positive", "[UnitPrice] > 0");
            t.HasCheckConstraint("CK_PurchaseReceiptLines_LineTotal_Positive", "[LineTotal] > 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.PurchaseReceiptId, x.ProductId }).IsUnique();

        builder.HasOne(x => x.PurchaseReceipt)
            .WithMany(r => r.Lines)
            .HasForeignKey(x => x.PurchaseReceiptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product)
            .WithMany(p => p.PurchaseLines)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleReceiptConfiguration : IEntityTypeConfiguration<SaleReceipt>
{
    public void Configure(EntityTypeBuilder<SaleReceipt> builder)
    {
        builder.ToTable("SaleReceipts", t =>
        {
            t.HasCheckConstraint("CK_SaleReceipts_TotalAmount_NonNegative", "[TotalAmount] >= 0");
            t.HasCheckConstraint("CK_SaleReceipts_ReceivedAmount_NonNegative", "[ReceivedAmount] >= 0");
            t.HasCheckConstraint("CK_SaleReceipts_ChangeAmount_NonNegative", "[ChangeAmount] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.VoucherCode).IsRequired().HasMaxLength(20);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Property(x => x.ReceivedAmount).HasPrecision(18, 2);
        builder.Property(x => x.ChangeAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaymentMethod).HasConversion<int>();
        builder.Property(x => x.Status).HasConversion<int>();

        builder.HasIndex(x => x.VoucherCode).IsUnique();
        builder.HasIndex(x => new { x.ReceiptDate, x.Status });

        builder.HasOne(x => x.Customer)
            .WithMany(c => c.SaleReceipts)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleReceiptLineConfiguration : IEntityTypeConfiguration<SaleReceiptLine>
{
    public void Configure(EntityTypeBuilder<SaleReceiptLine> builder)
    {
        builder.ToTable("SaleReceiptLines", t =>
        {
            t.HasCheckConstraint("CK_SaleReceiptLines_Quantity_Positive", "[Quantity] > 0");
            t.HasCheckConstraint("CK_SaleReceiptLines_UnitPrice_Positive", "[UnitPrice] > 0");
            t.HasCheckConstraint("CK_SaleReceiptLines_LineTotal_Positive", "[LineTotal] > 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.LineTotal).HasPrecision(18, 2);

        builder.HasIndex(x => new { x.SaleReceiptId, x.ProductId }).IsUnique();

        builder.HasOne(x => x.SaleReceipt)
            .WithMany(r => r.Lines)
            .HasForeignKey(x => x.SaleReceiptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Product)
            .WithMany(p => p.SaleLines)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockLedgerEntryConfiguration : IEntityTypeConfiguration<StockLedgerEntry>
{
    public void Configure(EntityTypeBuilder<StockLedgerEntry> builder)
    {
        builder.ToTable("StockLedgerEntries");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.VoucherCode).IsRequired().HasMaxLength(20);
        builder.Property(x => x.VoucherKind).HasConversion<int>();
        builder.Property(x => x.MovementType).HasConversion<int>();
        builder.Property(x => x.QuantityChange).HasPrecision(18, 3);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Property(x => x.BalanceAfter).HasPrecision(18, 3);

        builder.HasIndex(x => new { x.ProductId, x.TransactionDate });
        builder.HasIndex(x => new { x.VoucherKind, x.VoucherId });

        builder.HasOne(x => x.Product)
            .WithMany(p => p.StockLedgerEntries)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AccountingPeriodConfiguration : IEntityTypeConfiguration<AccountingPeriod>
{
    public void Configure(EntityTypeBuilder<AccountingPeriod> builder)
    {
        builder.ToTable("AccountingPeriods");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.YearMonth).IsRequired().HasMaxLength(7);
        builder.Property(x => x.Status).HasConversion<int>();

        builder.HasIndex(x => x.YearMonth).IsUnique();
    }
}

public class VoucherApprovalLogConfiguration : IEntityTypeConfiguration<VoucherApprovalLog>
{
    public void Configure(EntityTypeBuilder<VoucherApprovalLog> builder)
    {
        builder.ToTable("VoucherApprovalLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.VoucherKind).HasConversion<int>();
        builder.Property(x => x.FromStatus).HasConversion<int?>();
        builder.Property(x => x.ToStatus).HasConversion<int>();
        builder.Property(x => x.VoucherCode).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(50);

        builder.HasIndex(x => new { x.VoucherKind, x.VoucherId });
    }
}
