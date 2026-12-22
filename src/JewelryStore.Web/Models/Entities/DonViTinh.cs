namespace JewelryStore.Web.Models.Entities;

public class DonViTinh
{
    public string MaDVT { get; set; } = null!;

    public string TenDVT { get; set; } = null!;

    public bool ChoPhepSoLe { get; set; }

    public ICollection<LoaiSanPham> LoaiSanPhams { get; set; }
        = new List<LoaiSanPham>();
}