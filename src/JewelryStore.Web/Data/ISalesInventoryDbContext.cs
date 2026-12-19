using JewelryStore.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace JewelryStore.Web.Data;

/// <summary>
/// Hợp đồng truy xuất dữ liệu cho module Mua/Bán & Tồn kho.
/// Khi nhánh Database của Trâm (feature/db-schema-tram) merge vào develop,
/// DbContext chung chỉ cần implement interface này là toàn bộ Services dùng được ngay.
/// </summary>
public interface ISalesInventoryDbContext
{
    DbSet<Unit> Units { get; }
    DbSet<ProductType> ProductTypes { get; }
    DbSet<Product> Products { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<Customer> Customers { get; }
    DbSet<PurchaseReceipt> PurchaseReceipts { get; }
    DbSet<PurchaseReceiptLine> PurchaseReceiptLines { get; }
    DbSet<SaleReceipt> SaleReceipts { get; }
    DbSet<SaleReceiptLine> SaleReceiptLines { get; }
    DbSet<StockLedgerEntry> StockLedgerEntries { get; }
    DbSet<AccountingPeriod> AccountingPeriods { get; }
    DbSet<VoucherApprovalLog> VoucherApprovalLogs { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
