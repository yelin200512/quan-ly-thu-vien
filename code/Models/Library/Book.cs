using System.ComponentModel.DataAnnotations;

namespace MyDotnetProject.Models.Library;

public class Book
{
    public int Id { get; set; }

    [Required, StringLength(255)]
    public string Title { get; set; } = null!;

    [StringLength(20)]
    public string? Isbn { get; set; }

    public string? Description { get; set; }

    public int Stock { get; set; }

    public int? PublishYear { get; set; }

    public int? Pages { get; set; }

    /// <summary>Ảnh bìa, đường dẫn tương đối so với wwwroot.</summary>
    [StringLength(255)]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int AuthorId { get; set; }
    public Author Author { get; set; } = null!;

    public int PublisherId { get; set; }
    public Publisher Publisher { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
