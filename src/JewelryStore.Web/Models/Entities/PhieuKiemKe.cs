namespace JewelryStore.Web.Models.Entities;

public class PhieuKiemKe
{
    public string SoPhieuKK { get; set; } = null!;

    public DateTime NgayKiemKe { get; set; }

    public string MaNV_KiemKe { get; set; } = null!;

    public string TrangThaiXacNhan { get; set; }
        = "Chờ xác nhận";

    public string? MaNV_XacNhan { get; set; }

    public DateTime? NgayXacNhan { get; set; }

    public string? LyDoTuChoi { get; set; }

    public string? GhiChu { get; set; }

    public NguoiDung NguoiKiemKe { get; set; } = null!;

    public NguoiDung? NguoiXacNhan { get; set; }

    public ICollection<CtPhieuKiemKe> ChiTiets { get; set; }
        = new List<CtPhieuKiemKe>();
}