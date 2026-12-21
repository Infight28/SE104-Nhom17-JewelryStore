namespace JewelryStore.Web.Models.Entities;

public class NguoiDung
{
    public string MaNV { get; set; } = null!;

    public string TenNV { get; set; } = null!;

    public string VaiTro { get; set; } = null!;

    public string TenDangNhap { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public bool CoQuyenChuyenNguoc { get; set; }
        = false;

    public string TinhTrang { get; set; }
        = "Đang làm việc";
}