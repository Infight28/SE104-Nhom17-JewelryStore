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

    /// <summary>Phần quyền khác với mặc định của vai trò.</summary>
    public ICollection<QuyenNguoiDung> Quyens { get; set; }
        = new List<QuyenNguoiDung>();
}