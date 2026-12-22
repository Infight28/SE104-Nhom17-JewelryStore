
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class NhatKyThayDoiQuyDinhConfiguration
    : IEntityTypeConfiguration<NhatKyThayDoiQuyDinh>
{
    public void Configure(
        EntityTypeBuilder<NhatKyThayDoiQuyDinh> builder)
    {
        builder.ToTable("NHATKYTHAYDOIQUYDINH", table =>
        {
            table.HasCheckConstraint(
                "CK_NHATKYTHAYDOIQUYDINH_LoaiQuyDinh",
                "LEN(REPLACE(REPLACE(REPLACE([LoaiQuyDinh], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NHATKYTHAYDOIQUYDINH_MaDoiTuong",
                "LEN(REPLACE(REPLACE(REPLACE([MaDoiTuong], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_NHATKYTHAYDOIQUYDINH_GiaTriMoi",
                "LEN(REPLACE(REPLACE(REPLACE([GiaTriMoi], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
        });

        builder.HasKey(x => x.MaNhatKy);

        builder.Property(x => x.MaNhatKy)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.LoaiQuyDinh)
            .HasColumnType("varchar(40)")
            .IsRequired();

        builder.Property(x => x.MaDoiTuong)
            .HasColumnType("varchar(50)")
            .IsRequired();

        builder.Property(x => x.GiaTriCu)
            .HasColumnType("nvarchar(500)")
            .IsRequired(false);

        builder.Property(x => x.GiaTriMoi)
            .HasColumnType("nvarchar(500)")
            .IsRequired();

        // SQL Server tự ghi nhận thời điểm tạo nhật ký
        builder.Property(x => x.ThoiDiemCapNhat)
            .HasColumnType("datetime2(0)")
            .HasDefaultValueSql("SYSDATETIME()")
            .IsRequired();

        builder.Property(x => x.MaNV_CapNhat)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.GhiChu)
            .HasColumnType("nvarchar(255)")
            .IsRequired(false);

        // Khóa ngoại đến NGUOIDUNG
        builder.HasOne(x => x.NguoiCapNhat)
            .WithMany()
            .HasForeignKey(x => x.MaNV_CapNhat)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
