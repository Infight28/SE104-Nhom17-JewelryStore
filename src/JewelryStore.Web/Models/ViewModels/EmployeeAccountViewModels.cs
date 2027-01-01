using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace JewelryStore.Web.Models.ViewModels;

public abstract class EmployeeAccountFields
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên nhân viên.")]
    [StringLength(100, ErrorMessage = "Họ tên không vượt quá 100 ký tự.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(50, ErrorMessage = "Tên đăng nhập không vượt quá 50 ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9_.-]+$", ErrorMessage = "Tên đăng nhập chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    public string Role { get; set; } = "";

    // Trình duyệt không gửi ô bỏ tích, nên RightsSubmitted cho biết form có khung quyền hay không.
    public bool RightsSubmitted { get; set; }
    public List<string>? Rights { get; set; }

    // QĐ11: quyền chuyển ngược trạng thái dịch vụ, chỉ áp dụng cho nhân viên bán hàng đang làm việc.
    public bool CanRevertService { get; set; }
}

public sealed class CreateEmployeeViewModel : EmployeeAccountFields
{
    [Required(ErrorMessage = "Vui lòng nhập mã nhân viên.")]
    [StringLength(20, ErrorMessage = "Mã nhân viên không vượt quá 20 ký tự.")]
    [RegularExpression(@"^[A-Za-z0-9_.-]+$", ErrorMessage = "Mã nhân viên chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.")]
    public string EmployeeId { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu ban đầu.")]
    [StringLength(128, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có từ 6 đến 128 ký tự.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class EditEmployeeViewModel : EmployeeAccountFields
{
    // The route identifies the existing record; the primary key cannot be edited.
    [BindNever]
    public string EmployeeId { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn tình trạng tài khoản.")]
    public string Status { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng mở lại trang sửa tài khoản.")]
    [StringLength(64, MinimumLength = 64, ErrorMessage = "Phiên bản dữ liệu không hợp lệ. Vui lòng tải lại trang.")]
    public string Version { get; set; } = "";

    [StringLength(128, MinimumLength = 6, ErrorMessage = "Mật khẩu mới phải có từ 6 đến 128 ký tự.")]
    [DataType(DataType.Password)]
    public string? NewPassword { get; set; }

    [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [DataType(DataType.Password)]
    public string? ConfirmPassword { get; set; }
}
