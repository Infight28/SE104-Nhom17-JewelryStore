using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JewelryStore.Web.Data.Configurations;

internal static class Sql
{
    // CHECK [Col] IN (N'...', ...) với chuỗi Unicode tiếng Việt.
    public static string In(string column, params string[] values) =>
        $"[{column}] IN ({string.Join(", ", values.Select(v => $"N'{v}'"))})";
}

public class ServiceTypeConfiguration : IEntityTypeConfiguration<ServiceType>
{
    public void Configure(EntityTypeBuilder<ServiceType> builder)
    {
        builder.ToTable("ServiceTypes", t =>
            t.HasCheckConstraint("CK_ServiceTypes_BaseUnitPrice_NonNegative", "[BaseUnitPrice] >= 0"));
        builder.Property(x => x.BaseUnitPrice).HasPrecision(18, 0);
        builder.HasIndex(x => x.Code).IsUnique();

        // Danh mục dịch vụ mặc định theo Prototype (QĐ3); giá đổi sau này không ảnh hưởng phiếu cũ nhờ snapshot.
        builder.HasData(
            new ServiceType { Id = 1, Code = "DV001", Name = "Đánh bóng & làm mới trang sức", BaseUnitPrice = 50_000m, IsActive = true },
            new ServiceType { Id = 2, Code = "DV002", Name = "Làm sạch bằng sóng siêu âm", BaseUnitPrice = 30_000m, IsActive = true },
            new ServiceType { Id = 3, Code = "DV003", Name = "Khắc chữ laser theo yêu cầu", BaseUnitPrice = 100_000m, IsActive = true },
            new ServiceType { Id = 4, Code = "DV004", Name = "Gắn / thay đá trang sức", BaseUnitPrice = 150_000m, IsActive = true },
            new ServiceType { Id = 5, Code = "DV005", Name = "Sửa, hàn, chỉnh ni tay nhẫn", BaseUnitPrice = 120_000m, IsActive = true },
            new ServiceType { Id = 6, Code = "DV006", Name = "Xi mạ vàng 18K / bạch kim Rhodium", BaseUnitPrice = 250_000m, IsActive = true },
            new ServiceType { Id = 7, Code = "DV007", Name = "Cân thử & đo tuổi vàng quang phổ", BaseUnitPrice = 80_000m, IsActive = true });
    }
}

public class ServiceOrderConfiguration : IEntityTypeConfiguration<ServiceOrder>
{
    public void Configure(EntityTypeBuilder<ServiceOrder> builder)
    {
        builder.ToTable("ServiceOrders", t =>
        {
            t.HasCheckConstraint("CK_ServiceOrders_MinPrepayPercent", "[MinPrepayPercent] >= 0 AND [MinPrepayPercent] <= 100");
            t.HasCheckConstraint("CK_ServiceOrders_ApprovalStatus", Sql.In("ApprovalStatus",
                VoucherApprovalStatuses.Pending, VoucherApprovalStatuses.Approved,
                VoucherApprovalStatuses.Rejected, VoucherApprovalStatuses.Cancelled));
            t.HasCheckConstraint("CK_ServiceOrders_ProgressStatus", Sql.In("ProgressStatus",
                ServiceProgressStatuses.InProgress, ServiceProgressStatuses.Completed));
        });
        builder.Property(x => x.MinPrepayPercent).HasPrecision(5, 2);
        builder.HasIndex(x => x.VoucherCode).IsUnique();
        builder.HasIndex(x => x.VoucherDate);
        builder.HasIndex(x => x.CustomerPhone);

        builder.HasMany(x => x.Lines)
            .WithOne(x => x.ServiceOrder)
            .HasForeignKey(x => x.ServiceOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Payments)
            .WithOne(x => x.ServiceOrder)
            .HasForeignKey(x => x.ServiceOrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ServiceOrderLineConfiguration : IEntityTypeConfiguration<ServiceOrderLine>
{
    public void Configure(EntityTypeBuilder<ServiceOrderLine> builder)
    {
        const string lineTotal = "(([BaseUnitPrice] + [ExtraCost]) * [Quantity])";
        builder.ToTable("ServiceOrderLines", t =>
        {
            t.HasCheckConstraint("CK_ServiceOrderLines_Quantity_Positive", "[Quantity] >= 1");
            t.HasCheckConstraint("CK_ServiceOrderLines_Prices_NonNegative", "[BaseUnitPrice] >= 0 AND [ExtraCost] >= 0");
            t.HasCheckConstraint("CK_ServiceOrderLines_Prepaid_Range", $"[PrepaidAmount] >= 0 AND [PrepaidAmount] <= {lineTotal}");
            t.HasCheckConstraint("CK_ServiceOrderLines_Collected_Range", $"[CollectedAmount] >= 0 AND [CollectedAmount] <= {lineTotal}");
            t.HasCheckConstraint("CK_ServiceOrderLines_LineStatus", Sql.In("LineStatus",
                ServiceLineStatuses.NotDelivered, ServiceLineStatuses.Delivered));
        });
        builder.Property(x => x.BaseUnitPrice).HasPrecision(18, 0);
        builder.Property(x => x.ExtraCost).HasPrecision(18, 0);
        builder.Property(x => x.PrepaidAmount).HasPrecision(18, 0);
        builder.Property(x => x.CollectedAmount).HasPrecision(18, 0);
        builder.HasIndex(x => new { x.ServiceOrderId, x.LineNo }).IsUnique();

        builder.HasOne(x => x.ServiceType)
            .WithMany()
            .HasForeignKey(x => x.ServiceTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ServicePaymentConfiguration : IEntityTypeConfiguration<ServicePayment>
{
    public void Configure(EntityTypeBuilder<ServicePayment> builder)
    {
        builder.ToTable("ServicePayments", t =>
        {
            t.HasCheckConstraint("CK_ServicePayments_Amount_Positive", "[Amount] > 0");
            t.HasCheckConstraint("CK_ServicePayments_PaymentKind", Sql.In("PaymentKind",
                PaymentKinds.Prepayment, PaymentKinds.Additional, PaymentKinds.Remaining));
            t.HasCheckConstraint("CK_ServicePayments_PaymentMethod", Sql.In("PaymentMethod",
                PaymentMethods.Cash, PaymentMethods.BankTransfer));
        });
        builder.Property(x => x.Amount).HasPrecision(18, 0);
        builder.HasIndex(x => x.PaymentCode).IsUnique();
        builder.HasIndex(x => x.PaymentDate);

        // NoAction: tránh nhiều đường cascade (ServiceOrders -> Lines -> Payments) trên SQL Server.
        builder.HasOne(x => x.ServiceOrderLine)
            .WithMany()
            .HasForeignKey(x => x.ServiceOrderLineId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

public class StocktakeConfiguration : IEntityTypeConfiguration<Stocktake>
{
    public void Configure(EntityTypeBuilder<Stocktake> builder)
    {
        builder.ToTable("Stocktakes", t =>
            t.HasCheckConstraint("CK_Stocktakes_ApprovalStatus", Sql.In("ApprovalStatus",
                VoucherApprovalStatuses.Pending, VoucherApprovalStatuses.Approved, VoucherApprovalStatuses.Rejected)));
        builder.HasIndex(x => x.VoucherCode).IsUnique();
        builder.HasIndex(x => x.StocktakeDate);

        builder.HasMany(x => x.Lines)
            .WithOne(x => x.Stocktake)
            .HasForeignKey(x => x.StocktakeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class StocktakeLineConfiguration : IEntityTypeConfiguration<StocktakeLine>
{
    public void Configure(EntityTypeBuilder<StocktakeLine> builder)
    {
        builder.ToTable("StocktakeLines", t =>
        {
            t.HasCheckConstraint("CK_StocktakeLines_ActualQuantity_NonNegative", "[ActualQuantity] >= 0");
            // QĐ12: có chênh lệch thì bắt buộc có lý do.
            t.HasCheckConstraint("CK_StocktakeLines_Reason_WhenDifference",
                "[ActualQuantity] = [SystemQuantity] OR LEN(LTRIM(RTRIM(ISNULL([Reason], N'')))) > 0");
        });
        builder.Property(x => x.SystemQuantity).HasPrecision(18, 3);
        builder.Property(x => x.ActualQuantity).HasPrecision(18, 3);
        builder.HasIndex(x => new { x.StocktakeId, x.ProductId }).IsUnique();

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AccountingPeriodLogConfiguration : IEntityTypeConfiguration<AccountingPeriodLog>
{
    public void Configure(EntityTypeBuilder<AccountingPeriodLog> builder)
    {
        builder.ToTable("AccountingPeriodLogs");
        builder.Property(x => x.FromStatus).HasConversion<int>();
        builder.Property(x => x.ToStatus).HasConversion<int>();
        builder.HasIndex(x => x.YearMonth);
    }
}
