using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class SanPhamConfiguration
    : IEntityTypeConfiguration<SanPham>
{
    public void Configure(EntityTypeBuilder<SanPham> builder)
    {
        builder.ToTable("SANPHAM", table =>
        {
            table.HasCheckConstraint(
                "CK_SANPHAM_MaSP",
                "LEN(REPLACE(REPLACE(REPLACE([MaSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_SANPHAM_TenSP",
                "LEN(REPLACE(REPLACE(REPLACE([TenSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_SANPHAM_DonGiaMua",
                "[DonGiaMua] >= 0");

            table.HasCheckConstraint(
                "CK_SANPHAM_SoLuongTon",
                "[SoLuongTon] >= 0");

            table.HasCheckConstraint(
                "CK_SANPHAM_TinhTrang",
                "[TinhTrang] IN (N'Đang kinh doanh', N'Ngừng kinh doanh')");
        });

        // Khóa chính
        builder.HasKey(x => x.MaSP);

        builder.Property(x => x.MaSP)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.TenSP)
            .HasColumnType("nvarchar(150)")
            .IsRequired();

        builder.Property(x => x.MaLoaiSP)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.DonGiaMua)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.SoLuongTon)
            .HasColumnType("decimal(18,3)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(x => x.TinhTrang)
            .HasColumnType("nvarchar(50)")
            .HasDefaultValue("Đang kinh doanh")
            .IsRequired();

        // Khóa ngoại đến LOAISANPHAM
        builder.HasOne(x => x.LoaiSanPham)
            .WithMany(x => x.SanPhams)
            .HasForeignKey(x => x.MaLoaiSP)
            .OnDelete(DeleteBehavior.NoAction);
    }
}