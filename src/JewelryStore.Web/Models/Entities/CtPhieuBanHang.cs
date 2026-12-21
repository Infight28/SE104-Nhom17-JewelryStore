namespace JewelryStore.Web.Models.Entities;

public class CtPhieuBanHang
{
    public long MaCTPB { get; set; }

    public string SoPhieuBan { get; set; } = null!;

    public int SoDong { get; set; }

    public string MaSP { get; set; } = null!;

    public decimal SoLuong { get; set; }

    public decimal DonGiaBan { get; set; }

    public PhieuBanHang PhieuBanHang { get; set; } = null!;

    public SanPham SanPham { get; set; } = null!;
}