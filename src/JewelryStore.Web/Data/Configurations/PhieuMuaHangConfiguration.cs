
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data.Configurations;

public class PhieuMuaHangConfiguration
    : IEntityTypeConfiguration<PhieuMuaHang>
{
    public void Configure(EntityTypeBuilder<PhieuMuaHang> builder)
    {
        builder.ToTable("PHIEUMUAHANG", table =>
        {
            table.HasCheckConstraint(
                "CK_PHIEUMUAHANG_SoPhieuMua",
                "LEN(REPLACE(REPLACE(REPLACE([SoPhieuMua], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");

            table.HasCheckConstraint(
                "CK_PHIEUMUAHANG_TrangThaiXuLy",
                "[TrangThaiXuLy] IN (N'Chờ duyệt', N'Đã duyệt', N'Từ chối')");

            table.HasCheckConstraint(
                "CK_PHIEUMUAHANG_NgayXuLy",
                "[NgayXuLy] IS NULL OR [NgayXuLy] >= [NgayLap]");

            table.HasCheckConstraint(
                "CK_PHIEUMUAHANG_NguoiXuLy",
                "[MaNV_XuLy] IS NULL OR [MaNV_XuLy] <> [MaNV_Lap]");

            // Kiểm tra thông tin theo từng trạng thái
            table.HasCheckConstraint(
                "CK_PHIEUMUAHANG_ThongTinXuLy",
                """
                (
                    [TrangThaiXuLy] = N'Chờ duyệt'
                    AND [MaNV_XuLy] IS NULL
                    AND [NgayXuLy] IS NULL
                    AND [LyDoXuLy] IS NULL
                )
                OR
                (
                    [TrangThaiXuLy] = N'Đã duyệt'
                    AND [MaNV_XuLy] IS NOT NULL
                    AND [NgayXuLy] IS NOT NULL
                    AND [LyDoXuLy] IS NULL
                )
                OR
                (
                    [TrangThaiXuLy] = N'Từ chối'
                    AND [MaNV_XuLy] IS NOT NULL
                    AND [NgayXuLy] IS NOT NULL
                    AND [LyDoXuLy] IS NOT NULL
                    AND LEN(REPLACE(REPLACE(REPLACE(
                        [LyDoXuLy], CHAR(9), ''),
                        CHAR(10), ''), CHAR(13), '')) > 0
                )
                """);
        });

        // Khóa chính
        builder.HasKey(x => x.SoPhieuMua);

        builder.Property(x => x.SoPhieuMua)
            .HasColumnType("varchar(20)")
            .IsRequired()
            .ValueGeneratedNever();

        builder.Property(x => x.NgayLap)
            .HasColumnType("datetime2(0)")
            .IsRequired();

        builder.Property(x => x.MaNCC)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.MaNV_Lap)
            .HasColumnType("varchar(20)")
            .IsRequired();

        builder.Property(x => x.TrangThaiXuLy)
            .HasColumnType("nvarchar(30)")
            .HasDefaultValue("Chờ duyệt")
            .IsRequired();

        builder.Property(x => x.MaNV_XuLy)
            .HasColumnType("varchar(20)")
            .IsRequired(false);

        builder.Property(x => x.NgayXuLy)
            .HasColumnType("datetime2(0)")
            .IsRequired(false);

        builder.Property(x => x.LyDoXuLy)
            .HasColumnType("nvarchar(255)")
            .IsRequired(false);

        // Nhà cung cấp
        builder.HasOne(x => x.NhaCungCap)
            .WithMany()
            .HasForeignKey(x => x.MaNCC)
            .OnDelete(DeleteBehavior.NoAction);

        // Người lập phiếu
        builder.HasOne(x => x.NguoiLap)
            .WithMany()
            .HasForeignKey(x => x.MaNV_Lap)
            .OnDelete(DeleteBehavior.NoAction);

        // Người xử lý phiếu
        builder.HasOne(x => x.NguoiXuLy)
            .WithMany()
            .HasForeignKey(x => x.MaNV_XuLy)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
