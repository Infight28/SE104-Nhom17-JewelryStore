
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class NguoiDungConfiguration
    : IEntityTypeConfiguration<NguoiDung>
{
    public void Configure(EntityTypeBuilder<NguoiDung> builder)
    {
        builder.ToTable("NGUOIDUNG", table =>
        {
            table.HasCheckConstraint(
                "CK_NGUOIDUNG_MaNV",
                "LEN(REPLACE(REPLACE(REPLACE([MaNV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NGUOIDUNG_TenNV",
                "LEN(REPLACE(REPLACE(REPLACE([TenNV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NGUOIDUNG_TenDangNhap",
                "LEN(REPLACE(REPLACE(REPLACE([TenDangNhap], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NGUOIDUNG_MatKhau",
                "LEN(REPLACE(REPLACE(REPLACE([MatKhau], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NGUOIDUNG_TinhTrang",
                "[TinhTrang] IN (N'Đang làm việc', N'Đã nghỉ việc')");

            // Ba vai trò chính thức theo báo cáo
            table.HasCheckConstraint(
                "CK_NGUOIDUNG_VaiTro",
                "[VaiTro] IN ('NhanVienBanHang', 'NhanVienKho', 'QuanLy')");
        });

        builder.HasKey(x => x.MaNV);

        builder.Property(x => x.MaNV)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.TenNV)
            .HasColumnType("nvarchar(100)")
            .IsRequired();

        builder.Property(x => x.VaiTro)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.TenDangNhap)
            .HasColumnType("varchar(50)")
            .IsRequired();

        builder.Property(x => x.MatKhau)
            .HasColumnType("varchar(255)")
            .IsRequired();

        builder.Property(x => x.CoQuyenChuyenNguoc)
            .HasColumnType("bit")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.TinhTrang)
            .HasColumnType("nvarchar(30)")
            .HasDefaultValue("Đang làm việc")
            .IsRequired();

        builder.HasIndex(x => x.TenDangNhap)
            .IsUnique();
    }
}
