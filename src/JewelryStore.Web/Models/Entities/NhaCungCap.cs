namespace JewelryStore.Web.Models.Entities;

public class NhaCungCap
{
    public string MaNCC { get; set; } = null!;

    public string TenNCC { get; set; } = null!;

    public string? DiaChi { get; set; }

    public string? SoDienThoai { get; set; }

    public string TinhTrang { get; set; }
        = "Đang hợp tác";
}