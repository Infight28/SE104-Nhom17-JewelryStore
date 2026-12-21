
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class CtPhieuDichVuConfiguration
    : IEntityTypeConfiguration<CtPhieuDichVu>
{
    public void Configure(EntityTypeBuilder<CtPhieuDichVu> builder)
    {
        builder.ToTable("CT_PHIEUDICHVU", table =>
        {
            table.HasCheckConstraint(
                "CK_CT_PHIEUDICHVU_SoDong",
                "[SoDong] > 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUDICHVU_DonGiaDichVu",
                "[DonGiaDichVu] >= 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUDICHVU_ChiPhiRieng",
                "[ChiPhiRieng] >= 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUDICHVU_SoLuong",
                "[SoLuong] > 0");

            table.HasCheckConstraint(
                "CK_CT_PHIEUDICHVU_TraTruoc",
                """
                [TraTruoc] >= 0
                AND [TraTruoc] <= ROUND(
                    [SoLuong] *
                    ([DonGiaDichVu] + [ChiPhiRieng]), 2)
                """);

            table.HasCheckConstraint(
                "CK_CT_PHIEUDICHVU_TinhTrang",
                "[TinhTrang] IN (N'Chưa giao', N'Đã giao')");

            // Ràng buộc khi nhận giữ món đồ
            table.HasCheckConstraint(
                "CK_CT_PHIEUDICHVU_MonDo",
                """
                (
                    [MoTaMonDo] IS NULL
                    AND [TinhTrangTiepNhan] IS NULL
                )
                OR
                (
                    [SoLuong] = 1
                    AND [MoTaMonDo] IS NOT NULL
                    AND [TinhTrangTiepNhan] IS NOT NULL
                    AND LEN(REPLACE(REPLACE(REPLACE(
                        [MoTaMonDo], CHAR(9), ''),
                        CHAR(10), ''), CHAR(13), '')) > 0
                    AND LEN(REPLACE(REPLACE(REPLACE(
                        [TinhTrangTiepNhan], CHAR(9), ''),
                        CHAR(10), ''), CHAR(13), '')) > 0
                )
                """);
        });

        builder.HasKey(x => x.MaChiTiet);

        builder.Property(x => x.MaChiTiet)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.SoPhieuDV)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.SoDong)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(x => x.MaDichVu)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.DonGiaDichVu)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.ChiPhiRieng)
            .HasColumnType("decimal(19,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(x => x.SoLuong)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(x => x.TraTruoc)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.NgayGiaoDuKien)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.TinhTrang)
            .HasColumnType("nvarchar(20)")
            .HasDefaultValue("Chưa giao")
            .IsRequired();

        builder.Property(x => x.GhiChu)
            .HasColumnType("nvarchar(500)")
            .IsRequired(false);

        builder.Property(x => x.MoTaMonDo)
            .HasColumnType("nvarchar(500)")
            .IsRequired(false);

        builder.Property(x => x.TinhTrangTiepNhan)
            .HasColumnType("nvarchar(500)")
            .IsRequired(false);

        builder.HasIndex(x => new
        {
            x.SoPhieuDV,
            x.SoDong
        }).IsUnique();

        builder.HasOne(x => x.PhieuDichVu)
            .WithMany(x => x.ChiTiets)
            .HasForeignKey(x => x.SoPhieuDV)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.DichVu)
            .WithMany()
            .HasForeignKey(x => x.MaDichVu)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
