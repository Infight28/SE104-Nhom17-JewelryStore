namespace JewelryStore.Web.Models.Entities;

public class BaoCaoDoanhThuNgay
{
    public long MaBCDT_Ngay { get; set; }

    public long MaKy { get; set; }

    public DateOnly Ngay { get; set; }

    public int SoGiaoDichBan { get; set; }

    public decimal DoanhThuBan { get; set; }

    public int SoGiaoDichDV { get; set; }

    public decimal DoanhThuDV { get; set; }

    public decimal TongDoanhThuNgay { get; set; }

    public KyKeToan KyKeToan { get; set; } = null!;
}