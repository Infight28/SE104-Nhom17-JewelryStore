using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class LoaiSanPhamConfiguration
    : IEntityTypeConfiguration<LoaiSanPham>
{
    public void Configure(EntityTypeBuilder<LoaiSanPham> builder)
    {
        builder.ToTable("LOAISANPHAM", table =>
        {
            table.HasCheckConstraint(
                "CK_LOAISANPHAM_MaLoaiSP",
                "LEN(REPLACE(REPLACE(REPLACE([MaLoaiSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_LOAISANPHAM_TenLoaiSP",
                "LEN(REPLACE(REPLACE(REPLACE([TenLoaiSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_LOAISANPHAM_PhanTramLoiNhuan",
                "[PhanTramLoiNhuan] >= 0");
        });

        // Khóa chính
        builder.HasKey(x => x.MaLoaiSP);

        builder.Property(x => x.MaLoaiSP)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.TenLoaiSP)
            .HasColumnType("nvarchar(100)")
            .IsRequired();

        builder.Property(x => x.MaDVT)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.PhanTramLoiNhuan)
            .HasColumnType("decimal(9,6)")
            .IsRequired();

        // Tên loại sản phẩm không trùng
        builder.HasIndex(x => x.TenLoaiSP)
            .IsUnique();

        // Khóa ngoại đến DONVITINH
        builder.HasOne(x => x.DonViTinh)
            .WithMany(x => x.LoaiSanPhams)
            .HasForeignKey(x => x.MaDVT)
            .OnDelete(DeleteBehavior.NoAction);
    }
}