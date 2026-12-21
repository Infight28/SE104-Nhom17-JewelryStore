namespace JewelryStore.Web.Models.Entities;

public class LichSuTinhTrang
{
    public long MaLichSu { get; set; }

    public long MaChiTiet { get; set; }

    public string MaNV { get; set; } = null!;

    public DateTime ThoiDiemCapNhat { get; set; }

    public string TinhTrangCu { get; set; } = null!;

    public string TinhTrangMoi { get; set; } = null!;

    public string? LyDo { get; set; }

    public CtPhieuDichVu ChiTiet { get; set; } = null!;

    public NguoiDung NguoiDung { get; set; } = null!;
}