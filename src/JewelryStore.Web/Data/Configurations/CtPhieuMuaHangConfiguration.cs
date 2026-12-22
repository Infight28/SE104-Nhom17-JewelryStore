
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class CtPhieuMuaHangConfiguration
    : IEntityTypeConfiguration<CtPhieuMuaHang>
{
    public void Configure(EntityTypeBuilder<CtPhieuMuaHang> builder)
    {
        builder.ToTable("CT_PHIEUMUAHANG", table =>
        {
            table.HasCheckConstraint(
                "CK_CT_PHIEUMUAHANG_SoDong",
                "[SoDong] > 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUMUAHANG_SoLuong",
                "[SoLuong] > 0");

            // Đơn giá mua phải lớn hơn 0
            table.HasCheckConstraint(
                "CK_CT_PHIEUMUAHANG_DonGiaMua",
                "[DonGiaMua] > 0");
        });

        builder.HasKey(x => x.MaCTPM);

        builder.Property(x => x.MaCTPM)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.SoPhieuMua)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.SoDong)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(x => x.MaSP)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.SoLuong)
            .HasColumnType("decimal(18,3)")
            .IsRequired();

        builder.Property(x => x.DonGiaMua)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        // Không trùng số dòng trong cùng phiếu
        builder.HasIndex(x => new
        {
            x.SoPhieuMua,
            x.SoDong
        }).IsUnique();

        // Không trùng sản phẩm trong cùng phiếu
        builder.HasIndex(x => new
        {
            x.SoPhieuMua,
            x.MaSP
        }).IsUnique();

        // Khóa ngoại đến PHIEUMUAHANG
        builder.HasOne(x => x.PhieuMuaHang)
            .WithMany(x => x.ChiTiets)
            .HasForeignKey(x => x.SoPhieuMua)
            .OnDelete(DeleteBehavior.NoAction);

        // Khóa ngoại đến SANPHAM
        builder.HasOne(x => x.SanPham)
            .WithMany()
            .HasForeignKey(x => x.MaSP)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
