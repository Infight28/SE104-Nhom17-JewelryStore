namespace JewelryStore.Web.Models.Entities;

public class ThuTienDichVu
{
    public string MaPhieuThuDV { get; set; } = null!;

    public string SoPhieuDV { get; set; } = null!;

    public DateTime NgayThu { get; set; }

    public decimal SoTienThu { get; set; }

    public string LoaiThu { get; set; } = null!;

    public string HinhThucThanhToan { get; set; } = null!;

    public string MaNV_Thu { get; set; } = null!;

    public string? GhiChu { get; set; }

    public PhieuDichVu PhieuDichVu { get; set; } = null!;

    public NguoiDung NguoiThu { get; set; } = null!;
}