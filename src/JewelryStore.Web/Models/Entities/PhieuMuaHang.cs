namespace JewelryStore.Web.Models.Entities;

public class PhieuMuaHang
{
    public string SoPhieuMua { get; set; } = null!;

    public DateTime NgayLap { get; set; }

    public string MaNCC { get; set; } = null!;

    public string MaNV_Lap { get; set; } = null!;

    public string TrangThaiXuLy { get; set; }
        = "Chờ duyệt";

    public string? MaNV_XuLy { get; set; }

    public DateTime? NgayXuLy { get; set; }

    public string? LyDoXuLy { get; set; }

    public NhaCungCap NhaCungCap { get; set; } = null!;

    public NguoiDung NguoiLap { get; set; } = null!;

    public NguoiDung? NguoiXuLy { get; set; }

    public ICollection<CtPhieuMuaHang> ChiTiets { get; set; }
        = new List<CtPhieuMuaHang>();
}