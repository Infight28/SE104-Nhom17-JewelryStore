using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.ViewModels;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [MaxLength(50, ErrorMessage = "Tên đăng nhập không được vượt quá 50 ký tự.")]
    [Display(Name = "Tên đăng nhập")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MaxLength(128, ErrorMessage = "Mật khẩu không được vượt quá 128 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
    [MaxLength(128, ErrorMessage = "Mật khẩu hiện tại không được vượt quá 128 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có tối thiểu 6 ký tự.")]
    [MaxLength(128, ErrorMessage = "Mật khẩu mới không được vượt quá 128 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới.")]
    [MaxLength(128, ErrorMessage = "Mật khẩu xác nhận không được vượt quá 128 ký tự.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [DataType(DataType.Password)]
    [Display(Name = "Xác nhận mật khẩu mới")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class AccountSummaryViewModel
{
    public string MaNV { get; init; } = "";
    public string TenNV { get; init; } = "";
    public string TenDangNhap { get; init; } = "";
    public string VaiTro { get; init; } = "";
    public string TinhTrang { get; init; } = "";
    public bool CoQuyenChuyenNguoc { get; init; }
}
