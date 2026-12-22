
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class BaoCaoDoanhThuNgayConfiguration
    : IEntityTypeConfiguration<BaoCaoDoanhThuNgay>
{
    public void Configure(
        EntityTypeBuilder<BaoCaoDoanhThuNgay> builder)
    {
        builder.ToTable("BAOCAODOANHTHU_NGAY", table =>
        {
            table.HasCheckConstraint(
                "CK_BAOCAODOANHTHU_NGAY_SoGiaoDichBan",
                "[SoGiaoDichBan] >= 0");

            table.HasCheckConstraint(
                "CK_BAOCAODOANHTHU_NGAY_DoanhThuBan",
                "[DoanhThuBan] >= 0");

            table.HasCheckConstraint(
                "CK_BAOCAODOANHTHU_NGAY_SoGiaoDichDV",
                "[SoGiaoDichDV] >= 0");

            table.HasCheckConstraint(
                "CK_BAOCAODOANHTHU_NGAY_DoanhThuDV",
                "[DoanhThuDV] >= 0");

            table.HasCheckConstraint(
                "CK_BAOCAODOANHTHU_NGAY_TongDoanhThu",
                "[TongDoanhThuNgay] >= 0 AND [TongDoanhThuNgay] = [DoanhThuBan] + [DoanhThuDV]");

            // Chỉ lưu ngày có phát sinh giao dịch
            table.HasCheckConstraint(
                "CK_BAOCAODOANHTHU_NGAY_PhatSinh",
                "[SoGiaoDichBan] > 0 OR [SoGiaoDichDV] > 0");
        });

        builder.HasKey(x => x.MaBCDT_Ngay);

        builder.Property(x => x.MaBCDT_Ngay)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.MaKy)
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(x => x.Ngay)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.SoGiaoDichBan)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(x => x.DoanhThuBan)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.SoGiaoDichDV)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(x => x.DoanhThuDV)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.TongDoanhThuNgay)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        // Không trùng ngày trong cùng kỳ
        builder.HasIndex(x => new
        {
            x.MaKy,
            x.Ngay
        }).IsUnique();

        builder.HasOne(x => x.KyKeToan)
            .WithMany(x => x.BaoCaoDoanhThus)
            .HasForeignKey(x => x.MaKy)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
