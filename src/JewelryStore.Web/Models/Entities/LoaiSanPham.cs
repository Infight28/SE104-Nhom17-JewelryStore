namespace JewelryStore.Web.Models.Entities;

public class LoaiSanPham
{
    public string MaLoaiSP { get; set; } = null!;

    public string TenLoaiSP { get; set; } = null!;

    public string MaDVT { get; set; } = null!;

    public decimal PhanTramLoiNhuan { get; set; }

    public DonViTinh DonViTinh { get; set; } = null!;

    public ICollection<SanPham> SanPhams { get; set; }
        = new List<SanPham>();
}