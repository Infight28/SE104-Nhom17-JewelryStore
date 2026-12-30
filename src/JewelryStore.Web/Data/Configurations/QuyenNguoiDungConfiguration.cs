using JewelryStore.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JewelryStore.Web.Data.Configurations;

public class QuyenNguoiDungConfiguration : IEntityTypeConfiguration<QuyenNguoiDung>
{
    public void Configure(EntityTypeBuilder<QuyenNguoiDung> builder)
    {
        builder.ToTable("QUYENNGUOIDUNG", table => table.HasCheckConstraint(
            "CK_QUYENNGUOIDUNG_MaQuyen",
            "[MaQuyen] IN ('LapPhieuBan', 'LapPhieuDichVu', 'LapPhieuMua', 'LapPhieuKiemKe', " +
            "'XemGiaMua', 'QuanLyDanhMuc', 'XemBaoCaoTon', 'XemBaoCaoDoanhThu')"));

        builder.HasKey(x => new { x.MaNV, x.MaQuyen });

        builder.Property(x => x.MaNV).HasColumnType("varchar(20)").IsRequired();
        builder.Property(x => x.MaQuyen).HasColumnType("varchar(30)").IsRequired();
        builder.Property(x => x.DuocCap).HasColumnType("bit").IsRequired();

        // Quyền thuộc về tài khoản, không phải chứng từ, nên xóa cùng tài khoản.
        builder.HasOne<NguoiDung>()
            .WithMany(x => x.Quyens)
            .HasForeignKey(x => x.MaNV)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
