namespace JewelryStore.Web.Models.Entities;

public class CtPhieuKiemKe
{
    public long MaCTKK { get; set; }

    public string SoPhieuKK { get; set; } = null!;

    public string MaSP { get; set; } = null!;

    public decimal TonHeThong { get; set; }

    public decimal TonThucTe { get; set; }

    public decimal ChenhLech { get; private set; }

    public string? LyDoChenhLech { get; set; }

    public PhieuKiemKe PhieuKiemKe { get; set; } = null!;

    public SanPham SanPham { get; set; } = null!;
}