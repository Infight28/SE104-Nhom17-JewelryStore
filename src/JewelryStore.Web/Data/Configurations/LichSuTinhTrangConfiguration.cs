
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class LichSuTinhTrangConfiguration
    : IEntityTypeConfiguration<LichSuTinhTrang>
{
    public void Configure(EntityTypeBuilder<LichSuTinhTrang> builder)
    {
        builder.ToTable("LICHSUTINHTRANG", table =>
        {
            table.HasCheckConstraint(
                "CK_LICHSUTINHTRANG_TinhTrangCu",
                "[TinhTrangCu] IN (N'Chưa giao', N'Đã giao')");

            table.HasCheckConstraint(
                "CK_LICHSUTINHTRANG_TinhTrangMoi",
                "[TinhTrangMoi] IN (N'Chưa giao', N'Đã giao')");

            table.HasCheckConstraint(
                "CK_LICHSUTINHTRANG_ThayDoi",
                "[TinhTrangCu] <> [TinhTrangMoi]");

            // Bắt buộc có lý do khi chuyển ngược
            table.HasCheckConstraint(
                "CK_LICHSUTINHTRANG_LyDo",
                """
                (
                    [TinhTrangCu] <> N'Đã giao'
                    OR [TinhTrangMoi] <> N'Chưa giao'
                )
                OR
                (
                    [LyDo] IS NOT NULL
                    AND LEN(REPLACE(REPLACE(REPLACE(
                        [LyDo], CHAR(9), ''),
                        CHAR(10), ''), CHAR(13), '')) > 0
                )
                """);
        });

        builder.HasKey(x => x.MaLichSu);

        builder.Property(x => x.MaLichSu)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.MaChiTiet)
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(x => x.MaNV)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.ThoiDiemCapNhat)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("SYSDATETIME()")
            .IsRequired();

        builder.Property(x => x.TinhTrangCu)
            .HasColumnType("nvarchar(20)")
            .IsRequired();

        builder.Property(x => x.TinhTrangMoi)
            .HasColumnType("nvarchar(20)")
            .IsRequired();

        builder.Property(x => x.LyDo)
            .HasColumnType("nvarchar(500)")
            .IsRequired(false);

        builder.HasOne(x => x.ChiTiet)
            .WithMany(x => x.LichSuTinhTrangs)
            .HasForeignKey(x => x.MaChiTiet)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.NguoiDung)
            .WithMany()
            .HasForeignKey(x => x.MaNV)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
