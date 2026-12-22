
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class CtPhieuKiemKeConfiguration
    : IEntityTypeConfiguration<CtPhieuKiemKe>
{
    public void Configure(EntityTypeBuilder<CtPhieuKiemKe> builder)
    {
        builder.ToTable("CT_PHIEUKIEMKE", table =>
        {
            table.HasCheckConstraint(
                "CK_CT_PHIEUKIEMKE_TonHeThong",
                "[TonHeThong] >= 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUKIEMKE_TonThucTe",
                "[TonThucTe] >= 0");

            // Bắt buộc có lý do nếu tồn kho chênh lệch
            table.HasCheckConstraint(
                "CK_CT_PHIEUKIEMKE_LyDoChenhLech",
                """
                [TonThucTe] = [TonHeThong]
                OR
                (
                    [LyDoChenhLech] IS NOT NULL
                    AND LEN(REPLACE(REPLACE(REPLACE(
                        [LyDoChenhLech], CHAR(9), ''),
                        CHAR(10), ''), CHAR(13), '')) > 0
                )
                """);
        });

        builder.HasKey(x => x.MaCTKK);

        builder.Property(x => x.MaCTKK)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.SoPhieuKK)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.MaSP)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.TonHeThong)
            .HasColumnType("decimal(18,3)")
            .IsRequired();

        builder.Property(x => x.TonThucTe)
            .HasColumnType("decimal(18,3)")
            .IsRequired();

        // Cột được SQL Server tự động tính toán
        builder.Property(x => x.ChenhLech)
            .HasColumnType("decimal(18,3)")
            .HasComputedColumnSql(
                "CONVERT(decimal(18,3), [TonThucTe] - [TonHeThong])",
                stored: true);

        builder.Property(x => x.LyDoChenhLech)
            .HasColumnType("nvarchar(255)")
            .IsRequired(false);

        // Mỗi sản phẩm chỉ xuất hiện một lần trong phiếu
        builder.HasIndex(x => new
        {
            x.SoPhieuKK,
            x.MaSP
        }).IsUnique();

        builder.HasOne(x => x.PhieuKiemKe)
            .WithMany(x => x.ChiTiets)
            .HasForeignKey(x => x.SoPhieuKK)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.SanPham)
            .WithMany()
            .HasForeignKey(x => x.MaSP)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
