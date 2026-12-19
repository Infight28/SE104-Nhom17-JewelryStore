using JewelryStore.Web.Data.Configurations;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Data;

/// <summary>
/// DbContext tạm của module Dịch vụ/Thu tiền/Kiểm kê/Khóa kỳ.
/// Kế thừa SalesInventoryDbContext (bản copy nguyên văn từ nhánh Cường) để dùng chung bảng
/// AccountingPeriods, Products và sổ kho trên cùng một database, rồi thêm các bảng của module.
/// Khi Viễn có AppDbContext chung: chuyển các DbSet + ApplyConfiguration bên dưới sang đó và xóa lớp này.
/// </summary>
public class ServiceModuleDbContext(DbContextOptions<SalesInventoryDbContext> options)
    : SalesInventoryDbContext(options), IUnitOfWork
{
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<ServiceOrder> ServiceOrders => Set<ServiceOrder>();
    public DbSet<ServiceOrderLine> ServiceOrderLines => Set<ServiceOrderLine>();
    public DbSet<ServicePayment> ServicePayments => Set<ServicePayment>();
    public DbSet<Stocktake> Stocktakes => Set<Stocktake>();
    public DbSet<StocktakeLine> StocktakeLines => Set<StocktakeLine>();
    public DbSet<AccountingPeriodLog> AccountingPeriodLogs => Set<AccountingPeriodLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new ServiceTypeConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceOrderConfiguration());
        modelBuilder.ApplyConfiguration(new ServiceOrderLineConfiguration());
        modelBuilder.ApplyConfiguration(new ServicePaymentConfiguration());
        modelBuilder.ApplyConfiguration(new StocktakeConfiguration());
        modelBuilder.ApplyConfiguration(new StocktakeLineConfiguration());
        modelBuilder.ApplyConfiguration(new AccountingPeriodLogConfiguration());
    }
}
