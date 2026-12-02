using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyDotnetProject.Areas.Admin.Models;
using MyDotnetProject.Data;

namespace MyDotnetProject.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "admin")]
public class HomeAdmin : Controller
{
    private const int ChartMonths = 6;
    private const int MaxCategorySlices = 6;

    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    public HomeAdmin(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public IActionResult Index()
    {
        ViewData["Title"] = "Thống kê";

        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var finePerDay = _config.GetValue("Library:FinePerDay", 2000m);

        var vm = new DashboardViewModel();

        // ----- Kho sách -----
        vm.TotalTitles = _context.Books.Count();
        vm.TotalCategories = _context.Categories.Count();
        vm.TotalAuthors = _context.Authors.Count();
        vm.TotalPublishers = _context.Publishers.Count();
        vm.AvailableCopies = _context.Books.Sum(b => (int?)b.Stock) ?? 0;
        vm.BorrowedCopies = _context.LoanItems.Count(i => i.ReturnedDate == null);
        vm.OutOfStockTitles = _context.Books.Count(b => b.IsActive && b.Stock == 0);

        // ----- Độc giả (tài khoản role user) -----
        vm.TotalReaders = _context.Users.Count(u => u.role == "user");
        vm.LockedReaders = _context.Users.Count(u => u.role == "user" && !u.is_active);

        // ----- Quá hạn hiện tại -----
        var overdueDueDates = _context.LoanItems
            .Where(i => i.ReturnedDate == null && i.Loan.DueDate < today)
            .Select(i => i.Loan.DueDate)
            .ToList();
        vm.OverdueCopies = overdueDueDates.Count;
        vm.PendingFine = overdueDueDates.Sum(d => (decimal)(today - d.Date).Days * finePerDay);
        vm.OverdueLoans = _context.Loans.Count(l => l.DueDate < today && l.Items.Any(i => i.ReturnedDate == null));

        // ----- Tháng này -----
        vm.LoansThisMonth = _context.Loans.Count(l => l.BorrowDate >= monthStart);
        vm.BorrowedThisMonth = _context.LoanItems.Count(i => i.Loan.BorrowDate >= monthStart);
        vm.ReturnedThisMonth = _context.LoanItems.Count(i => i.ReturnedDate >= monthStart);
        vm.FinesThisMonth = _context.LoanItems
            .Where(i => i.ReturnedDate >= monthStart)
            .Sum(i => (decimal?)i.FineAmount) ?? 0;

        // ----- Trạng thái phiếu mượn -----
        vm.LoansReturned = _context.Loans.Count(l => !l.Items.Any(i => i.ReturnedDate == null));
        vm.LoansOverdue = vm.OverdueLoans;
        vm.LoansBorrowing = _context.Loans.Count(l => l.Items.Any(i => i.ReturnedDate == null)) - vm.OverdueLoans;

        BuildMonthlyChart(vm, today);
        BuildCategoryChart(vm);
        BuildTopBooks(vm);
        BuildTopReaders(vm);
        BuildOverdueList(vm, today, finePerDay);

        return View(vm);
    }

    /// <summary>Số lượt mượn và số lượt trả theo từng tháng trong ChartMonths tháng gần nhất.</summary>
    private void BuildMonthlyChart(DashboardViewModel vm, DateTime today)
    {
        var months = Enumerable.Range(0, ChartMonths)
            .Select(i => new DateTime(today.Year, today.Month, 1).AddMonths(i - (ChartMonths - 1)))
            .ToList();
        var first = months[0];

        var borrowDates = _context.LoanItems
            .Where(i => i.Loan.BorrowDate >= first)
            .Select(i => i.Loan.BorrowDate)
            .ToList();

        var returnDates = _context.LoanItems
            .Where(i => i.ReturnedDate >= first)
            .Select(i => i.ReturnedDate!.Value)
            .ToList();

        foreach (var m in months)
        {
            vm.MonthLabels.Add($"Th {m.Month}/{m.Year % 100:D2}");
            vm.MonthBorrowed.Add(borrowDates.Count(d => d.Year == m.Year && d.Month == m.Month));
            vm.MonthReturned.Add(returnDates.Count(d => d.Year == m.Year && d.Month == m.Month));
        }
    }

    /// <summary>Số đầu sách theo danh mục; gộp phần còn lại vào "Khác".</summary>
    private void BuildCategoryChart(DashboardViewModel vm)
    {
        var groups = _context.Books
            .GroupBy(b => b.Category.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name)
            .ToList();

        foreach (var g in groups.Take(MaxCategorySlices))
        {
            vm.CategoryLabels.Add(g.Name);
            vm.CategoryCounts.Add(g.Count);
        }

        var others = groups.Skip(MaxCategorySlices).Sum(g => g.Count);
        if (others > 0)
        {
            vm.CategoryLabels.Add("Khác");
            vm.CategoryCounts.Add(others);
        }
    }

    private void BuildTopBooks(DashboardViewModel vm)
    {
        var top = _context.LoanItems
            .GroupBy(i => i.BookId)
            .Select(g => new { BookId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToList();

        var ids = top.Select(t => t.BookId).ToList();
        var books = _context.Books
            .Where(b => ids.Contains(b.Id))
            .Select(b => new { b.Id, b.Title, Author = b.Author.Name, b.ImageUrl })
            .ToDictionary(b => b.Id);

        foreach (var t in top)
        {
            var b = books[t.BookId];
            vm.TopBooks.Add(new TopBookRow(b.Id, b.Title, b.Author, b.ImageUrl, t.Count));
        }
    }

    private void BuildTopReaders(DashboardViewModel vm)
    {
        var top = _context.LoanItems
            .GroupBy(i => i.Loan.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToList();

        var ids = top.Select(t => t.UserId).ToList();
        var users = _context.Users
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.name, u.email })
            .ToDictionary(u => u.Id);

        foreach (var t in top)
        {
            var u = users[t.UserId];
            vm.TopReaders.Add(new TopReaderRow(u.name, u.email, t.Count));
        }
    }

    /// <summary>Các cuốn quá hạn lâu nhất, để thủ thư liên hệ thu hồi.</summary>
    private void BuildOverdueList(DashboardViewModel vm, DateTime today, decimal finePerDay)
    {
        var rows = _context.LoanItems
            .Where(i => i.ReturnedDate == null && i.Loan.DueDate < today)
            .OrderBy(i => i.Loan.DueDate)
            .Take(8)
            .Select(i => new
            {
                i.LoanId,
                Reader = i.Loan.User.name,
                Book = i.Book.Title,
                i.Loan.DueDate,
            })
            .ToList();

        foreach (var r in rows)
        {
            var lateDays = (today - r.DueDate.Date).Days;
            vm.Overdue.Add(new OverdueRow(r.LoanId, $"PM{r.LoanId:D5}", r.Reader, r.Book, r.DueDate, lateDays, lateDays * finePerDay));
        }
    }
}
