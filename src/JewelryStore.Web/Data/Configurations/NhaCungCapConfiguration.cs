using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class NhaCungCapConfiguration
    : IEntityTypeConfiguration<NhaCungCap>
{
    public void Configure(EntityTypeBuilder<NhaCungCap> builder)
    {
        builder.ToTable("NHACUNGCAP", table =>
        {
            table.HasCheckConstraint(
                "CK_NHACUNGCAP_MaNCC",
                "LEN(REPLACE(REPLACE(REPLACE([MaNCC], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NHACUNGCAP_TenNCC",
                "LEN(REPLACE(REPLACE(REPLACE([TenNCC], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NHACUNGCAP_TinhTrang",
                "[TinhTrang] IN (N'Đang hợp tác', N'Ngừng hợp tác')");
        });

        builder.HasKey(x => x.MaNCC);

        builder.Property(x => x.MaNCC)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.TenNCC)
            .HasColumnType("nvarchar(150)")
            .IsRequired();

        builder.Property(x => x.DiaChi)
            .HasColumnType("nvarchar(255)")
            .IsRequired(false);

        builder.Property(x => x.SoDienThoai)
            .HasColumnType("varchar(20)")
            .IsRequired(false);

        builder.Property(x => x.TinhTrang)
            .HasColumnType("nvarchar(50)")
            .HasDefaultValue("Đang hợp tác")
            .IsRequired();
    }
}