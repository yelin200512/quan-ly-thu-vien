using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MyDotnetProject.Areas.Admin.Models;

public class LoanFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn người mượn")]
    [Display(Name = "Người mượn")]
    public int UserId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày mượn")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày mượn")]
    public DateTime BorrowDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Vui lòng chọn hạn trả")]
    [DataType(DataType.Date)]
    [Display(Name = "Hạn trả")]
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự")]
    [Display(Name = "Ghi chú")]
    public string? Note { get; set; }

    /// <summary>Các sách được tick chọn.</summary>
    public List<int> BookIds { get; set; } = new();

    [BindNever] public List<SelectListItem> Users { get; set; } = new();
    [BindNever] public List<AvailableBookRow> Books { get; set; } = new();
    [BindNever] public int MaxBooks { get; set; }
}

/// <summary>Sách còn có thể cho mượn, hiển thị trong form tạo phiếu.</summary>
public record AvailableBookRow(int Id, string Title, string Author, int Stock, string? ImageUrl);
