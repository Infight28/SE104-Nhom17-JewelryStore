namespace JewelryStore.Web.Models.Entities;

public class PhieuBanHang
{
    public string SoPhieuBan { get; set; } = null!;

    public DateTime NgayLap { get; set; }

    public string? TenKhachHang { get; set; }

    public string MaNV_Lap { get; set; } = null!;

    public string PhuongThucThanhToan { get; set; } = null!;

    public decimal TongTien { get; set; }

    public decimal SoTienNhan { get; set; }

    public NguoiDung NguoiLap { get; set; } = null!;

    public ICollection<CtPhieuBanHang> ChiTiets { get; set; }
        = new List<CtPhieuBanHang>();
}