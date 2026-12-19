using JewelryStore.Web.Data.Configurations;
using JewelryStore.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Data;

public class SalesInventoryDbContext : DbContext, ISalesInventoryDbContext
{
    public SalesInventoryDbContext(DbContextOptions<SalesInventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<ProductType> ProductTypes => Set<ProductType>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
    public DbSet<PurchaseReceiptLine> PurchaseReceiptLines => Set<PurchaseReceiptLine>();
    public DbSet<SaleReceipt> SaleReceipts => Set<SaleReceipt>();
    public DbSet<SaleReceiptLine> SaleReceiptLines => Set<SaleReceiptLine>();
    public DbSet<StockLedgerEntry> StockLedgerEntries => Set<StockLedgerEntry>();
    public DbSet<AccountingPeriod> AccountingPeriods => Set<AccountingPeriod>();
    public DbSet<VoucherApprovalLog> VoucherApprovalLogs => Set<VoucherApprovalLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new UnitConfiguration());
        modelBuilder.ApplyConfiguration(new ProductTypeConfiguration());
        modelBuilder.ApplyConfiguration(new ProductConfiguration());
        modelBuilder.ApplyConfiguration(new SupplierConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.ApplyConfiguration(new PurchaseReceiptConfiguration());
        modelBuilder.ApplyConfiguration(new PurchaseReceiptLineConfiguration());
        modelBuilder.ApplyConfiguration(new SaleReceiptConfiguration());
        modelBuilder.ApplyConfiguration(new SaleReceiptLineConfiguration());
        modelBuilder.ApplyConfiguration(new StockLedgerEntryConfiguration());
        modelBuilder.ApplyConfiguration(new AccountingPeriodConfiguration());
        modelBuilder.ApplyConfiguration(new VoucherApprovalLogConfiguration());
    }
}
