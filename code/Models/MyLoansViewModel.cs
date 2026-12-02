namespace MyDotnetProject.Models;

/// <summary>Dữ liệu trang "Sách của tôi": chỉ gồm phiếu mượn của chính người đăng nhập.</summary>
public class MyLoansViewModel
{
    /// <summary>Sách đang mượn (chưa trả), hạn trả gần nhất lên đầu.</summary>
    public List<MyLoanRow> Current { get; set; } = new();

    /// <summary>Sách đã trả, mới nhất lên đầu.</summary>
    public List<MyLoanRow> History { get; set; } = new();

    public int HistoryTotal { get; set; }
    public decimal TotalFinePaid { get; set; }
    public decimal FinePerDay { get; set; }

    public int OverdueCount => Current.Count(r => r.LateDays > 0);
    public decimal PendingFine => Current.Sum(r => r.Fine);
}

/// <summary>
/// Với sách đang mượn: LateDays/Fine là số ngày trễ và tiền phạt tạm tính tính đến hôm nay.
/// Với sách đã trả: là số ngày trễ và tiền phạt đã chốt lúc trả.
/// </summary>
public record MyLoanRow(
    string LoanCode,
    string Title,
    string Author,
    string? ImageUrl,
    DateTime BorrowDate,
    DateTime DueDate,
    DateTime? ReturnedDate,
    int LateDays,
    decimal Fine)
{
    public int DaysLeft => (DueDate.Date - DateTime.Today).Days;
}
