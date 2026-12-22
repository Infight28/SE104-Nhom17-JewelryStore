
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class ThuTienDichVuConfiguration
    : IEntityTypeConfiguration<ThuTienDichVu>
{
    public void Configure(EntityTypeBuilder<ThuTienDichVu> builder)
    {
        builder.ToTable("THUTIENDICHVU", table =>
        {
            table.HasCheckConstraint(
                "CK_THUTIENDICHVU_MaPhieuThuDV",
                "LEN(REPLACE(REPLACE(REPLACE([MaPhieuThuDV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_THUTIENDICHVU_SoTienThu",
                "[SoTienThu] > 0");

            table.HasCheckConstraint(
                "CK_THUTIENDICHVU_LoaiThu",
                "[LoaiThu] IN (N'Thu trả trước', N'Thu phần còn lại')");

            table.HasCheckConstraint(
                "CK_THUTIENDICHVU_HinhThucThanhToan",
                "[HinhThucThanhToan] IN (N'Tiền mặt', N'Chuyển khoản')");
        });

        builder.HasKey(x => x.MaPhieuThuDV);

        builder.Property(x => x.MaPhieuThuDV)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.SoPhieuDV)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.NgayThu)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        builder.Property(x => x.SoTienThu)
            .HasColumnType("decimal(19,2)")
            .IsRequired();

        builder.Property(x => x.LoaiThu)
            .HasColumnType("nvarchar(50)")
            .IsRequired();

        builder.Property(x => x.HinhThucThanhToan)
            .HasColumnType("nvarchar(30)")
            .IsRequired();

        builder.Property(x => x.MaNV_Thu)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.GhiChu)
            .HasColumnType("nvarchar(255)")
            .IsRequired(false);

        builder.HasOne(x => x.PhieuDichVu)
            .WithMany(x => x.CacLanThu)
            .HasForeignKey(x => x.SoPhieuDV)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.NguoiThu)
            .WithMany()
            .HasForeignKey(x => x.MaNV_Thu)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
