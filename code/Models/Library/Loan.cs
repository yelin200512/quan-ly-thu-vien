using System.ComponentModel.DataAnnotations;
using MyDotnetProject.Models.User;

namespace MyDotnetProject.Models.Library;

/// <summary>Phiếu mượn: một người mượn một hoặc nhiều cuốn sách trong cùng một lần.</summary>
public class Loan
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public Users User { get; set; } = null!;

    public DateTime BorrowDate { get; set; }

    /// <summary>Hạn trả. Trả sau ngày này sẽ bị phạt theo số ngày trễ.</summary>
    public DateTime DueDate { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<LoanItem> Items { get; set; } = new List<LoanItem>();

    // Các thuộc tính tính toán (không lưu DB); cần Include(Items) trước khi dùng.
    public string Code => $"PM{Id:D5}";
    public bool IsReturned => Items.Count > 0 && Items.All(i => i.ReturnedDate != null);
    public bool IsOverdue => !IsReturned && DueDate.Date < DateTime.Today;
    public decimal TotalFine => Items.Sum(i => i.FineAmount);
}

/// <summary>Một cuốn sách trong phiếu mượn, được trả riêng từng cuốn.</summary>
public class LoanItem
{
    public int Id { get; set; }

    public int LoanId { get; set; }
    public Loan Loan { get; set; } = null!;

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    /// <summary>Null = chưa trả.</summary>
    public DateTime? ReturnedDate { get; set; }

    /// <summary>Tiền phạt trả trễ, chốt tại thời điểm trả.</summary>
    public decimal FineAmount { get; set; }

    /// <summary>Số ngày trễ tính đến ngày asOf (hoặc ngày trả).</summary>
    public int LateDays(DateTime asOf) => Math.Max(0, (asOf.Date - Loan.DueDate.Date).Days);
}
