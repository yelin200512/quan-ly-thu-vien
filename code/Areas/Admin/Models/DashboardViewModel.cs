namespace MyDotnetProject.Areas.Admin.Models;

public class DashboardViewModel
{
    // Kho sách
    public int TotalTitles { get; set; }
    public int TotalCategories { get; set; }
    public int TotalAuthors { get; set; }
    public int TotalPublishers { get; set; }
    public int AvailableCopies { get; set; }
    public int BorrowedCopies { get; set; }
    public int TotalCopies => AvailableCopies + BorrowedCopies;
    public int OutOfStockTitles { get; set; }

    // Độc giả
    public int TotalReaders { get; set; }
    public int LockedReaders { get; set; }

    // Mượn / trả hiện tại
    public int OverdueCopies { get; set; }
    public int OverdueLoans { get; set; }
    public decimal PendingFine { get; set; }

    // Tháng này
    public int LoansThisMonth { get; set; }
    public int BorrowedThisMonth { get; set; }
    public int ReturnedThisMonth { get; set; }
    public decimal FinesThisMonth { get; set; }

    // Trạng thái phiếu (toàn bộ)
    public int LoansBorrowing { get; set; }
    public int LoansOverdue { get; set; }
    public int LoansReturned { get; set; }
    public int TotalLoans => LoansBorrowing + LoansOverdue + LoansReturned;

    // Biểu đồ
    public List<string> MonthLabels { get; set; } = new();
    public List<int> MonthBorrowed { get; set; } = new();
    public List<int> MonthReturned { get; set; } = new();
    public List<string> CategoryLabels { get; set; } = new();
    public List<int> CategoryCounts { get; set; } = new();

    // Bảng xếp hạng và cảnh báo
    public List<TopBookRow> TopBooks { get; set; } = new();
    public List<TopReaderRow> TopReaders { get; set; } = new();
    public List<OverdueRow> Overdue { get; set; } = new();
}

public record TopBookRow(int BookId, string Title, string Author, string? ImageUrl, int Count);

public record TopReaderRow(string Name, string Email, int Count);

public record OverdueRow(int LoanId, string LoanCode, string Reader, string Book, DateTime DueDate, int LateDays, decimal EstimatedFine);

/// <summary>Thẻ số liệu: tone là primary | secondary | success | error | warning | info.</summary>
public record StatCardModel(string Title, string Value, string Sub, string Icon, string Tone);
