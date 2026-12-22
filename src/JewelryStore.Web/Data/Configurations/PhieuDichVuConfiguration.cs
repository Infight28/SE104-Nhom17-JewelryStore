
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class PhieuDichVuConfiguration
    : IEntityTypeConfiguration<PhieuDichVu>
{
    public void Configure(EntityTypeBuilder<PhieuDichVu> builder)
    {
        builder.ToTable("PHIEUDICHVU", table =>
        {
            table.HasCheckConstraint(
                "CK_PHIEUDICHVU_SoPhieuDV",
                "LEN(REPLACE(REPLACE(REPLACE([SoPhieuDV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_PHIEUDICHVU_TenKhachHang",
                "LEN(REPLACE(REPLACE(REPLACE([TenKhachHang], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_PHIEUDICHVU_SoDienThoai",
                "LEN(REPLACE(REPLACE(REPLACE([SoDienThoai], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_PHIEUDICHVU_TiLeTraTruocApDung",
                "[TiLeTraTruocApDung] >= 0 AND [TiLeTraTruocApDung] <= 1");
        });

        builder.HasKey(x => x.SoPhieuDV);

        builder.Property(x => x.SoPhieuDV)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.NgayLap)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        builder.Property(x => x.TenKhachHang)
            .HasColumnType("nvarchar(100)")
            .IsRequired();

        builder.Property(x => x.SoDienThoai)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.MaNV_Lap)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.TiLeTraTruocApDung)
            .HasColumnType("decimal(5,4)")
            .IsRequired();

        builder.HasOne(x => x.NguoiLap)
            .WithMany()
            .HasForeignKey(x => x.MaNV_Lap)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
