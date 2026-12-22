namespace JewelryStore.Web.Models.Entities;

public class CtPhieuMuaHang
{
    public long MaCTPM { get; set; }

    public string SoPhieuMua { get; set; } = null!;

    public int SoDong { get; set; }

    public string MaSP { get; set; } = null!;

    public decimal SoLuong { get; set; }

    public decimal DonGiaMua { get; set; }

    public PhieuMuaHang PhieuMuaHang { get; set; } = null!;

    public SanPham SanPham { get; set; } = null!;
}