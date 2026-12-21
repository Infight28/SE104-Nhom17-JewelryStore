namespace JewelryStore.Web.Models.Entities;

public class BaoCaoTonKhoThang
{
    public long MaBCTon { get; set; }

    public long MaKy { get; set; }

    public string MaSP { get; set; } = null!;

    public decimal TonDau { get; set; }

    public decimal SoLuongMua { get; set; }

    public decimal SoLuongBan { get; set; }

    public decimal TonCuoi { get; set; }

    public KyKeToan KyKeToan { get; set; } = null!;

    public SanPham SanPham { get; set; } = null!;
}