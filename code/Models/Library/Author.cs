using System.ComponentModel.DataAnnotations;

namespace MyDotnetProject.Models.Library;

public class Author
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = null!;

    [StringLength(100)]
    public string? Nationality { get; set; }

    public int? BirthYear { get; set; }

    public string? Bio { get; set; }

    /// <summary>Ảnh chân dung, đường dẫn tương đối so với wwwroot.</summary>
    [StringLength(255)]
    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Book> Books { get; set; } = new List<Book>();
}
