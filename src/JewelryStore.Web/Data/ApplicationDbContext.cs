
using Microsoft.EntityFrameworkCore;
using JewelryStore.Web.Models.Entities;

namespace JewelryStore.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Nhóm 1: Danh mục sản phẩm
    public DbSet<DonViTinh> DonViTinhs => Set<DonViTinh>();
    public DbSet<LoaiSanPham> LoaiSanPhams => Set<LoaiSanPham>();
    public DbSet<SanPham> SanPhams => Set<SanPham>();

    // Nhóm 2: Danh mục và cấu hình
    public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>();
    public DbSet<DichVu> DichVus => Set<DichVu>();
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<QuyenNguoiDung> QuyenNguoiDungs => Set<QuyenNguoiDung>();
    public DbSet<ThamSo> ThamSos => Set<ThamSo>();

    // Nhóm 3: Mua bán hàng
    public DbSet<PhieuMuaHang> PhieuMuaHangs => Set<PhieuMuaHang>();
    public DbSet<CtPhieuMuaHang> CtPhieuMuaHangs => Set<CtPhieuMuaHang>();

    public DbSet<PhieuBanHang> PhieuBanHangs => Set<PhieuBanHang>();
    public DbSet<CtPhieuBanHang> CtPhieuBanHangs => Set<CtPhieuBanHang>();

    // Nhóm 4: Dịch vụ
    public DbSet<PhieuDichVu> PhieuDichVus => Set<PhieuDichVu>();
    public DbSet<CtPhieuDichVu> CtPhieuDichVus => Set<CtPhieuDichVu>();
    public DbSet<ThuTienDichVu> ThuTienDichVus => Set<ThuTienDichVu>();
    public DbSet<LichSuTinhTrang> LichSuTinhTrangs => Set<LichSuTinhTrang>();

    // Nhóm 5: Kiểm kê kho
    public DbSet<PhieuKiemKe> PhieuKiemKes => Set<PhieuKiemKe>();
    public DbSet<CtPhieuKiemKe> CtPhieuKiemKes => Set<CtPhieuKiemKe>();

    // Nhóm 6: Báo cáo và nhật ký
    public DbSet<KyKeToan> KyKeToans => Set<KyKeToan>();

    public DbSet<BaoCaoTonKhoThang> BaoCaoTonKhoThangs 
        => Set<BaoCaoTonKhoThang>();

    public DbSet<BaoCaoDoanhThuNgay> BaoCaoDoanhThuNgays 
        => Set<BaoCaoDoanhThuNgay>();

    public DbSet<NhatKyThayDoiQuyDinh> NhatKyThayDoiQuyDinhs 
        => Set<NhatKyThayDoiQuyDinh>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}
