
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class BaoCaoTonKhoThangConfiguration
    : IEntityTypeConfiguration<BaoCaoTonKhoThang>
{
    public void Configure(
        EntityTypeBuilder<BaoCaoTonKhoThang> builder)
    {
        builder.ToTable("BAOCAOTONKHO_THANG", table =>
        {
            table.HasCheckConstraint(
                "CK_BAOCAOTONKHO_THANG_TonDau",
                "[TonDau] >= 0");

            table.HasCheckConstraint(
                "CK_BAOCAOTONKHO_THANG_SoLuongMua",
                "[SoLuongMua] >= 0");

            table.HasCheckConstraint(
                "CK_BAOCAOTONKHO_THANG_SoLuongBan",
                "[SoLuongBan] >= 0");

            table.HasCheckConstraint(
                "CK_BAOCAOTONKHO_THANG_TonCuoi",
                "[TonCuoi] >= 0");

            // Kiểm tra công thức tồn cuối kỳ
            table.HasCheckConstraint(
                "CK_BAOCAOTONKHO_THANG_CongThuc",
                "[TonCuoi] = [TonDau] + [SoLuongMua] - [SoLuongBan]");
        });

        builder.HasKey(x => x.MaBCTon);

        builder.Property(x => x.MaBCTon)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.MaKy)
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(x => x.MaSP)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.TonDau)
            .HasColumnType("decimal(18,3)")
            .IsRequired();

        builder.Property(x => x.SoLuongMua)
            .HasColumnType("decimal(18,3)")
            .IsRequired();

        builder.Property(x => x.SoLuongBan)
            .HasColumnType("decimal(18,3)")
            .IsRequired();

        builder.Property(x => x.TonCuoi)
            .HasColumnType("decimal(18,3)")
            .IsRequired();

        // Một sản phẩm chỉ có một dòng báo cáo trong kỳ
        builder.HasIndex(x => new
        {
            x.MaKy,
            x.MaSP
        }).IsUnique();

        builder.HasOne(x => x.KyKeToan)
            .WithMany(x => x.BaoCaoTonKhos)
            .HasForeignKey(x => x.MaKy)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.SanPham)
            .WithMany()
            .HasForeignKey(x => x.MaSP)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
