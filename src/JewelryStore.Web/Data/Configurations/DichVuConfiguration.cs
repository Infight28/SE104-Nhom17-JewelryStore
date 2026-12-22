using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class DichVuConfiguration
    : IEntityTypeConfiguration<DichVu>
{
    public void Configure(EntityTypeBuilder<DichVu> builder)
    {
        builder.ToTable("DICHVU", table =>
        {
            table.HasCheckConstraint(
                "CK_DICHVU_MaDichVu",
                "LEN(REPLACE(REPLACE(REPLACE([MaDichVu], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_DICHVU_TenDichVu",
                "LEN(REPLACE(REPLACE(REPLACE([TenDichVu], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_DICHVU_DonGiaCoBan",
                "[DonGiaCoBan] >= 0");

            table.HasCheckConstraint(
                "CK_DICHVU_TinhTrang",
                "[TinhTrang] IN (N'Đang hoạt động', N'Ngừng hoạt động')");
        });

        builder.HasKey(x => x.MaDichVu);

        builder.Property(x => x.MaDichVu)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.TenDichVu)
            .HasColumnType("nvarchar(150)")
            .IsRequired();

        builder.Property(x => x.DonGiaCoBan)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.TinhTrang)
            .HasColumnType("nvarchar(50)")
            .HasDefaultValue("Đang hoạt động")
            .IsRequired();
    }
}