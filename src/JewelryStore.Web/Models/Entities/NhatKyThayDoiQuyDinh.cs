namespace JewelryStore.Web.Models.Entities;

public class NhatKyThayDoiQuyDinh
{
    public long MaNhatKy { get; set; }

    public string LoaiQuyDinh { get; set; } = null!;

    public string MaDoiTuong { get; set; } = null!;

    public string? GiaTriCu { get; set; }

    public string GiaTriMoi { get; set; } = null!;

    public DateTime ThoiDiemCapNhat { get; set; }

    public string MaNV_CapNhat { get; set; } = null!;

    public string? GhiChu { get; set; }

    public NguoiDung NguoiCapNhat { get; set; } = null!;
}