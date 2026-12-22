
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class PhieuBanHangConfiguration
    : IEntityTypeConfiguration<PhieuBanHang>
{
    public void Configure(EntityTypeBuilder<PhieuBanHang> builder)
    {
        builder.ToTable("PHIEUBANHANG", table =>
        {
            table.HasCheckConstraint(
                "CK_PHIEUBANHANG_SoPhieuBan",
                "LEN(REPLACE(REPLACE(REPLACE([SoPhieuBan], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_PHIEUBANHANG_TongTien",
                "[TongTien] >= 0");

            table.HasCheckConstraint(
                "CK_PHIEUBANHANG_SoTienNhan",
                "[SoTienNhan] >= 0");

            table.HasCheckConstraint(
                "CK_PHIEUBANHANG_PhuongThucThanhToan",
                "[PhuongThucThanhToan] IN (N'Tiền mặt', N'Chuyển khoản')");

            table.HasCheckConstraint(
                "CK_PHIEUBANHANG_ThanhToan",
                """
                (
                    [PhuongThucThanhToan] = N'Tiền mặt'
                    AND [SoTienNhan] >= [TongTien]
                )
                OR
                (
                    [PhuongThucThanhToan] = N'Chuyển khoản'
                    AND [SoTienNhan] = [TongTien]
                )
                """);
        });

        builder.HasKey(x => x.SoPhieuBan);

        builder.Property(x => x.SoPhieuBan)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.NgayLap)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        builder.Property(x => x.TenKhachHang)
            .HasColumnType("nvarchar(100)")
            .IsRequired(false);

        builder.Property(x => x.MaNV_Lap)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.PhuongThucThanhToan)
            .HasColumnType("nvarchar(30)")
            .IsRequired();

        builder.Property(x => x.TongTien)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.SoTienNhan)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.HasOne(x => x.NguoiLap)
            .WithMany()
            .HasForeignKey(x => x.MaNV_Lap)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
