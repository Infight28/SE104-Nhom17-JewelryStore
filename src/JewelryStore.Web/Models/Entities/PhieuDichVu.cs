namespace JewelryStore.Web.Models.Entities;

public class PhieuDichVu
{
    public string SoPhieuDV { get; set; } = null!;

    public DateTime NgayLap { get; set; }

    public string TenKhachHang { get; set; } = null!;

    public string SoDienThoai { get; set; } = null!;

    public string MaNV_Lap { get; set; } = null!;

    public decimal TiLeTraTruocApDung { get; set; }

    public NguoiDung NguoiLap { get; set; } = null!;

    public ICollection<CtPhieuDichVu> ChiTiets { get; set; }
        = new List<CtPhieuDichVu>();

    public ICollection<ThuTienDichVu> CacLanThu { get; set; }
        = new List<ThuTienDichVu>();
}