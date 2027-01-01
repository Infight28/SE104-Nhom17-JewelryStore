namespace JewelryStore.Web.Models.Entities;

/// <summary>Quyền của một nhân viên khác với mặc định của vai trò: cấp thêm hoặc thu hồi.</summary>
public class QuyenNguoiDung
{
    public string MaNV { get; set; } = null!;

    public string MaQuyen { get; set; } = null!;

    public bool DuocCap { get; set; }
}
