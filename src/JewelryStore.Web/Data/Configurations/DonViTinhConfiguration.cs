using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class DonViTinhConfiguration
    : IEntityTypeConfiguration<DonViTinh>
{
    public void Configure(EntityTypeBuilder<DonViTinh> builder)
    {
        // Tên bảng và ràng buộc CHECK
        builder.ToTable("DONVITINH", table =>
        {
            table.HasCheckConstraint(
                "CK_DONVITINH_MaDVT",
                "LEN(REPLACE(REPLACE(REPLACE([MaDVT], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_DONVITINH_TenDVT",
                "LEN(REPLACE(REPLACE(REPLACE([TenDVT], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
        });

        // Khóa chính
        builder.HasKey(x => x.MaDVT);

        builder.Property(x => x.MaDVT)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.TenDVT)
            .HasColumnType("nvarchar(50)")
            .IsRequired();

        builder.Property(x => x.ChoPhepSoLe)
            .HasColumnType("bit")
            .IsRequired();

        // Tên đơn vị tính không được trùng
        builder.HasIndex(x => x.TenDVT)
            .IsUnique();
    }
}