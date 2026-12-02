using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MyDotnetProject.Areas.Admin.Models;

/// <summary>Các form có ảnh: file tải lên, ảnh hiện tại (lấy từ DB, không tin dữ liệu từ form) và cờ xóa ảnh.</summary>
public abstract class ImageFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Ảnh")]
    public IFormFile? ImageFile { get; set; }

    [BindNever]
    public string? ImageUrl { get; set; }

    public bool RemoveImage { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
    [StringLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự")]
    [Display(Name = "Tên danh mục")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }
}

public class AuthorFormViewModel : ImageFormViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên tác giả")]
    [StringLength(150, ErrorMessage = "Tên tác giả tối đa 150 ký tự")]
    [Display(Name = "Tên tác giả")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Quốc tịch tối đa 100 ký tự")]
    [Display(Name = "Quốc tịch")]
    public string? Nationality { get; set; }

    [Range(1, 2100, ErrorMessage = "Năm sinh không hợp lệ")]
    [Display(Name = "Năm sinh")]
    public int? BirthYear { get; set; }

    [Display(Name = "Tiểu sử")]
    public string? Bio { get; set; }
}

public class PublisherFormViewModel : ImageFormViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên nhà xuất bản")]
    [StringLength(150, ErrorMessage = "Tên nhà xuất bản tối đa 150 ký tự")]
    [Display(Name = "Tên nhà xuất bản")]
    public string Name { get; set; } = string.Empty;

    [StringLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự")]
    [Display(Name = "Địa chỉ")]
    public string? Address { get; set; }

    [StringLength(30, ErrorMessage = "Số điện thoại tối đa 30 ký tự")]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [StringLength(150, ErrorMessage = "Email tối đa 150 ký tự")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(255, ErrorMessage = "Website tối đa 255 ký tự")]
    [Display(Name = "Website")]
    public string? Website { get; set; }
}

public class BookFormViewModel : ImageFormViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên sách")]
    [StringLength(255, ErrorMessage = "Tên sách tối đa 255 ký tự")]
    [Display(Name = "Tên sách")]
    public string Title { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "ISBN tối đa 20 ký tự")]
    [Display(Name = "ISBN")]
    public string? Isbn { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục")]
    [Display(Name = "Danh mục")]
    public int CategoryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn tác giả")]
    [Display(Name = "Tác giả")]
    public int AuthorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn nhà xuất bản")]
    [Display(Name = "Nhà xuất bản")]
    public int PublisherId { get; set; }

    [Range(0, 1000000, ErrorMessage = "Số bản không hợp lệ")]
    [Display(Name = "Số bản (còn trong kho)")]
    public int Stock { get; set; }

    [Range(1000, 2100, ErrorMessage = "Năm xuất bản không hợp lệ")]
    [Display(Name = "Năm xuất bản")]
    public int? PublishYear { get; set; }

    [Range(1, 100000, ErrorMessage = "Số trang không hợp lệ")]
    [Display(Name = "Số trang")]
    public int? Pages { get; set; }

    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Display(Name = "Cho mượn")]
    public bool IsActive { get; set; } = true;

    [BindNever] public List<SelectListItem> Categories { get; set; } = new();
    [BindNever] public List<SelectListItem> Authors { get; set; } = new();
    [BindNever] public List<SelectListItem> Publishers { get; set; } = new();
}

/// <summary>Dữ liệu cho hộp thoại xác nhận xóa dùng chung.</summary>
public record DeleteModalModel(int Id, string Message);

/// <summary>Dữ liệu cho ô chọn ảnh dùng chung.</summary>
public record ImageFieldModel(string Label, string? CurrentUrl);

/// <summary>Ảnh thu nhỏ trong bảng danh sách; hiện icon khi chưa có ảnh.</summary>
public record ThumbModel(string? Url, string Icon, bool Large = false);
