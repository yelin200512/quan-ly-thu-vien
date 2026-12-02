using System.ComponentModel.DataAnnotations;

namespace MyDotnetProject.Areas.Admin.Models;

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [Display(Name = "Họ tên")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Mật khẩu")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required]
    [Display(Name = "Vai trò")]
    public string Role { get; set; } = "user";

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;
}
