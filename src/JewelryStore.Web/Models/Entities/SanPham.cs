namespace JewelryStore.Web.Models.Entities;

public class SanPham
{
    public string MaSP { get; set; } = null!;

    public string TenSP { get; set; } = null!;

    public string MaLoaiSP { get; set; } = null!;

    public decimal DonGiaMua { get; set; }

    public decimal SoLuongTon { get; set; } = 0;

    public string TinhTrang { get; set; }
        = "Đang kinh doanh";

    public LoaiSanPham LoaiSanPham { get; set; } = null!;
}