using System.ComponentModel.DataAnnotations;

namespace MyDotnetProject.Models.Library;

public class Publisher
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = null!;

    [StringLength(255)]
    public string? Address { get; set; }

    [StringLength(30)]
    public string? Phone { get; set; }

    [StringLength(150)]
    public string? Email { get; set; }

    [StringLength(255)]
    public string? Website { get; set; }

    /// <summary>Logo, đường dẫn tương đối so với wwwroot.</summary>
    [StringLength(255)]
    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Book> Books { get; set; } = new List<Book>();
}
