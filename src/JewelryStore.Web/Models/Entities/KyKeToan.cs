namespace JewelryStore.Web.Models.Entities;

public class KyKeToan
{
    public long MaKy { get; set; }

    public int Thang { get; set; }

    public int Nam { get; set; }

    public string TrangThai { get; set; }
        = "Mở";

    public DateTime? NgayChot { get; set; }

    public DateTime? NgayKhoa { get; set; }

    public string? MaNV_Chot { get; set; }

    public string? GhiChu { get; set; }

    public NguoiDung? NguoiChot { get; set; }

    public ICollection<BaoCaoTonKhoThang> BaoCaoTonKhos { get; set; }
        = new List<BaoCaoTonKhoThang>();

    public ICollection<BaoCaoDoanhThuNgay> BaoCaoDoanhThus { get; set; }
        = new List<BaoCaoDoanhThuNgay>();
}