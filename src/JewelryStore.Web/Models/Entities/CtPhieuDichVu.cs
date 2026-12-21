namespace JewelryStore.Web.Models.Entities;

public class CtPhieuDichVu
{
    public long MaChiTiet { get; set; }

    public string SoPhieuDV { get; set; } = null!;

    public int SoDong { get; set; }

    public string MaDichVu { get; set; } = null!;

    public decimal DonGiaDichVu { get; set; }

    public decimal ChiPhiRieng { get; set; } = 0;

    public int SoLuong { get; set; }

    public decimal TraTruoc { get; set; }

    public DateOnly NgayGiaoDuKien { get; set; }

    public string TinhTrang { get; set; }
        = "Chưa giao";

    public string? GhiChu { get; set; }

    public string? MoTaMonDo { get; set; }

    public string? TinhTrangTiepNhan { get; set; }

    public PhieuDichVu PhieuDichVu { get; set; } = null!;

    public DichVu DichVu { get; set; } = null!;

    public ICollection<LichSuTinhTrang> LichSuTinhTrangs { get; set; }
        = new List<LichSuTinhTrang>();
}