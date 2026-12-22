
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class KyKeToanConfiguration
    : IEntityTypeConfiguration<KyKeToan>
{
    public void Configure(EntityTypeBuilder<KyKeToan> builder)
    {
        builder.ToTable("KYKETOAN", table =>
        {
            table.HasCheckConstraint(
                "CK_KYKETOAN_Thang",
                "[Thang] >= 1 AND [Thang] <= 12");

            table.HasCheckConstraint(
                "CK_KYKETOAN_Nam",
                "[Nam] >= 2000");

            table.HasCheckConstraint(
                "CK_KYKETOAN_TrangThai",
                "[TrangThai] IN (N'Mở', N'Đã chốt', N'Đã khóa')");

            table.HasCheckConstraint(
                "CK_KYKETOAN_NgayKhoa",
                "[NgayKhoa] IS NULL OR ([NgayChot] IS NOT NULL AND [NgayKhoa] >= [NgayChot])");

            // Kiểm tra thông tin theo trạng thái kỳ
            table.HasCheckConstraint(
                "CK_KYKETOAN_ThongTinChotKy",
                """
                (
                    [TrangThai] = N'Mở'
                    AND [MaNV_Chot] IS NULL
                    AND [NgayChot] IS NULL
                    AND [NgayKhoa] IS NULL
                )
                OR
                (
                    [TrangThai] = N'Đã chốt'
                    AND [MaNV_Chot] IS NOT NULL
                    AND [NgayChot] IS NOT NULL
                    AND [NgayKhoa] IS NULL
                )
                OR
                (
                    [TrangThai] = N'Đã khóa'
                    AND [MaNV_Chot] IS NOT NULL
                    AND [NgayChot] IS NOT NULL
                    AND [NgayKhoa] IS NOT NULL
                )
                """);
        });

        builder.HasKey(x => x.MaKy);

        builder.Property(x => x.MaKy)
            .HasColumnType("bigint")
            .UseIdentityColumn();

        builder.Property(x => x.Thang)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(x => x.Nam)
            .HasColumnType("int")
            .IsRequired();

        builder.Property(x => x.TrangThai)
            .HasColumnType("nvarchar(30)")
            .HasDefaultValue("Mở")
            .IsRequired();

        builder.Property(x => x.NgayChot)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        builder.Property(x => x.NgayKhoa)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        builder.Property(x => x.MaNV_Chot)
            .HasColumnType("varchar(20)")
            .IsRequired(false);

        builder.Property(x => x.GhiChu)
            .HasColumnType("nvarchar(255)")
            .IsRequired(false);

        // Mỗi tháng trong một năm chỉ có một kỳ
        builder.HasIndex(x => new
        {
            x.Thang,
            x.Nam
        }).IsUnique();

        builder.HasOne(x => x.NguoiChot)
            .WithMany()
            .HasForeignKey(x => x.MaNV_Chot)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
