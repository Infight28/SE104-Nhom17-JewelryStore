
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class PhieuKiemKeConfiguration
    : IEntityTypeConfiguration<PhieuKiemKe>
{
    public void Configure(EntityTypeBuilder<PhieuKiemKe> builder)
    {
        builder.ToTable("PHIEUKIEMKE", table =>
        {
            table.HasCheckConstraint(
                "CK_PHIEUKIEMKE_SoPhieuKK",
                "LEN(REPLACE(REPLACE(REPLACE([SoPhieuKK], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_PHIEUKIEMKE_TrangThaiXacNhan",
                "[TrangThaiXacNhan] IN (N'Chờ xác nhận', N'Đã xác nhận')");

            table.HasCheckConstraint(
                "CK_PHIEUKIEMKE_NgayXacNhan",
                "[NgayXacNhan] IS NULL OR [NgayXacNhan] >= [NgayKiemKe]");

            table.HasCheckConstraint(
                "CK_PHIEUKIEMKE_NguoiXacNhan",
                "[MaNV_XacNhan] IS NULL OR [MaNV_XacNhan] <> [MaNV_KiemKe]");

            // Kiểm tra thông tin xác nhận theo trạng thái
            table.HasCheckConstraint(
                "CK_PHIEUKIEMKE_ThongTinXacNhan",
                """
                (
                    [TrangThaiXacNhan] = N'Chờ xác nhận'
                    AND [MaNV_XacNhan] IS NULL
                    AND [NgayXacNhan] IS NULL
                )
                OR
                (
                    [TrangThaiXacNhan] = N'Đã xác nhận'
                    AND [MaNV_XacNhan] IS NOT NULL
                    AND [NgayXacNhan] IS NOT NULL
                )
                """);
        });

        builder.HasKey(x => x.SoPhieuKK);

        builder.Property(x => x.SoPhieuKK)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.NgayKiemKe)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        builder.Property(x => x.MaNV_KiemKe)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.TrangThaiXacNhan)
            .HasColumnType("nvarchar(30)")
            .HasDefaultValue("Chờ xác nhận")
            .IsRequired();

        builder.Property(x => x.MaNV_XacNhan)
            .HasColumnType("varchar(20)")
            .IsRequired(false);

        builder.Property(x => x.NgayXacNhan)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        builder.Property(x => x.GhiChu)
            .HasColumnType("nvarchar(255)")
            .IsRequired(false);

        // Người thực hiện kiểm kê
        builder.HasOne(x => x.NguoiKiemKe)
            .WithMany()
            .HasForeignKey(x => x.MaNV_KiemKe)
            .OnDelete(DeleteBehavior.NoAction);

        // Người xác nhận kiểm kê
        builder.HasOne(x => x.NguoiXacNhan)
            .WithMany()
            .HasForeignKey(x => x.MaNV_XacNhan)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
