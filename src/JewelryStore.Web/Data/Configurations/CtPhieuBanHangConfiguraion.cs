
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class CtPhieuBanHangConfiguration
    : IEntityTypeConfiguration<CtPhieuBanHang>
{
    public void Configure(EntityTypeBuilder<CtPhieuBanHang> builder)
    {
        builder.ToTable("CT_PHIEUBANHANG", table =>
        {
            table.HasCheckConstraint(
                "CK_CT_PHIEUBANHANG_SoDong",
                "[SoDong] > 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUBANHANG_SoLuong",
                "[SoLuong] > 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUBANHANG_DonGiaBan",
                "[DonGiaBan] >= 0");
        });

        builder.HasKey(x => x.MaCTPB);

        builder.Property(x => x.MaCTPB)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.SoPhieuBan)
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

        builder.Property(x => x.DonGiaBan)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.SoPhieuBan,
            x.SoDong
        }).IsUnique();

        builder.HasOne(x => x.PhieuBanHang)
            .WithMany(x => x.ChiTiets)
            .HasForeignKey(x => x.SoPhieuBan)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.SanPham)
            .WithMany()
            .HasForeignKey(x => x.MaSP)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
