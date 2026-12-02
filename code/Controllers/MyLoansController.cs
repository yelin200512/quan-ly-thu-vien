using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyDotnetProject.Data;
using MyDotnetProject.Models;

namespace MyDotnetProject.Controllers;

/// <summary>Người dùng xem sách mình đang mượn và lịch sử mượn. Chỉ đọc, không nhận tham số id.</summary>
[Authorize]
public class MyLoansController : Controller
{
    private const int HistoryLimit = 50;

    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    public MyLoansController(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public IActionResult Index()
    {
        // Luôn lấy Id từ cookie đăng nhập, không bao giờ từ request, nên không xem được phiếu của người khác
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Challenge();
        }

        ViewData["Title"] = "Sách của tôi";

        var today = DateTime.Today;
        var finePerDay = _config.GetValue("Library:FinePerDay", 2000m);

        var items = _context.LoanItems
            .AsNoTracking()
            .Where(i => i.Loan.UserId == userId)
            .Select(i => new
            {
                i.LoanId,
                Title = i.Book.Title,
                Author = i.Book.Author.Name,
                i.Book.ImageUrl,
                i.Loan.BorrowDate,
                i.Loan.DueDate,
                i.ReturnedDate,
                i.FineAmount,
            })
            .ToList();

        var vm = new MyLoansViewModel { FinePerDay = finePerDay };

        vm.Current = items
            .Where(i => i.ReturnedDate == null)
            .OrderBy(i => i.DueDate)
            .ThenBy(i => i.Title)
            .Select(i =>
            {
                var late = Math.Max(0, (today - i.DueDate.Date).Days);
                return new MyLoanRow($"PM{i.LoanId:D5}", i.Title, i.Author, i.ImageUrl,
                    i.BorrowDate, i.DueDate, null, late, late * finePerDay);
            })
            .ToList();

        var returned = items.Where(i => i.ReturnedDate != null).ToList();
        vm.HistoryTotal = returned.Count;
        vm.TotalFinePaid = returned.Sum(i => i.FineAmount);
        vm.History = returned
            .OrderByDescending(i => i.ReturnedDate)
            .Take(HistoryLimit)
            .Select(i =>
            {
                var late = Math.Max(0, (i.ReturnedDate!.Value.Date - i.DueDate.Date).Days);
                return new MyLoanRow($"PM{i.LoanId:D5}", i.Title, i.Author, i.ImageUrl,
                    i.BorrowDate, i.DueDate, i.ReturnedDate, late, i.FineAmount);
            })
            .ToList();

        return View(vm);
    }
}
