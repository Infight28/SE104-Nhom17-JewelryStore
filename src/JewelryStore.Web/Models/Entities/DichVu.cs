namespace JewelryStore.Web.Models.Entities;

public class DichVu
{
    public string MaDichVu { get; set; } = null!;

    public string TenDichVu { get; set; } = null!;

    public decimal DonGiaCoBan { get; set; }

    public string TinhTrang { get; set; }
        = "Đang hoạt động";
}