using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyDotnetProject.Areas.Admin.Models;
using MyDotnetProject.Data;
using MyDotnetProject.Models.Library;

namespace MyDotnetProject.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "admin")]
public class LoansController : Controller
{
    private const int PageSize = 10;

    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    public LoansController(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    private int LoanDays => _config.GetValue("Library:LoanDays", 14);
    private decimal FinePerDay => _config.GetValue("Library:FinePerDay", 2000m);
    private int MaxBooks => _config.GetValue("Library:MaxBooksPerLoan", 5);

    // status: borrowing (đang mượn), overdue (quá hạn), returned (đã trả)
    public IActionResult Index(string? search, string? status, int page = 1)
    {
        ViewData["Title"] = "Mượn / trả sách";
        ViewData["Search"] = search;
        ViewData["Status"] = status;

        var today = DateTime.Today;
        var query = _context.Loans.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(l => l.User.name.Contains(search) || l.User.email.Contains(search));
        }

        query = status switch
        {
            "borrowing" => query.Where(l => l.Items.Any(i => i.ReturnedDate == null)),
            "overdue" => query.Where(l => l.DueDate < today && l.Items.Any(i => i.ReturnedDate == null)),
            "returned" => query.Where(l => !l.Items.Any(i => i.ReturnedDate == null)),
            _ => query,
        };

        var total = query.Count();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var loans = query
            .Include(l => l.User)
            .Include(l => l.Items)
            .OrderByDescending(l => l.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        ViewData["Page"] = page;
        ViewData["TotalPages"] = totalPages;
        ViewData["Total"] = total;
        ViewData["FinePerDay"] = FinePerDay;

        return View(loans);
    }

    public IActionResult Details(int id)
    {
        var loan = LoadLoan(id);
        if (loan == null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Phiếu mượn " + loan.Code;
        ViewData["FinePerDay"] = FinePerDay;
        return View(loan);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Tạo phiếu mượn";

        var model = new LoanFormViewModel
        {
            BorrowDate = DateTime.Today,
            DueDate = DateTime.Today.AddDays(LoanDays),
        };
        return View(LoadOptions(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(LoanFormViewModel model)
    {
        ViewData["Title"] = "Tạo phiếu mượn";

        model.BookIds = model.BookIds.Distinct().ToList();
        Validate(model);

        if (!ModelState.IsValid)
        {
            return View(LoadOptions(model));
        }

        var books = _context.Books.Where(b => model.BookIds.Contains(b.Id)).ToList();

        var loan = new Loan
        {
            UserId = model.UserId,
            BorrowDate = model.BorrowDate.Date,
            DueDate = model.DueDate.Date,
            Note = model.Note,
        };

        foreach (var book in books)
        {
            book.Stock -= 1; // mỗi cuốn mượn giảm 1 bản trong kho
            loan.Items.Add(new LoanItem { BookId = book.Id });
        }

        _context.Loans.Add(loan);
        _context.SaveChanges();

        TempData["Success"] = $"Đã tạo phiếu mượn {loan.Code}.";
        return RedirectToAction(nameof(Details), new { id = loan.Id });
    }

    /// <summary>Trả một cuốn trong phiếu (id là Id của dòng LoanItem).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Return(int id)
    {
        var item = _context.LoanItems
            .Include(i => i.Loan)
            .Include(i => i.Book)
            .FirstOrDefault(i => i.Id == id);

        if (item == null)
        {
            return NotFound();
        }

        if (item.ReturnedDate != null)
        {
            TempData["Error"] = "Cuốn sách này đã được trả trước đó.";
            return RedirectToAction(nameof(Details), new { id = item.LoanId });
        }

        var fine = MarkReturned(item, DateTime.Today);
        _context.SaveChanges();

        TempData["Success"] = fine > 0
            ? $"Đã trả \"{item.Book.Title}\". Phạt trả trễ: {fine:N0} ₫."
            : $"Đã trả \"{item.Book.Title}\".";
        return RedirectToAction(nameof(Details), new { id = item.LoanId });
    }

    /// <summary>Trả tất cả sách chưa trả trong phiếu.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ReturnAll(int id)
    {
        var loan = LoadLoan(id, track: true);
        if (loan == null)
        {
            return NotFound();
        }

        var pending = loan.Items.Where(i => i.ReturnedDate == null).ToList();
        if (pending.Count == 0)
        {
            TempData["Error"] = "Phiếu này đã trả hết sách.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var totalFine = pending.Sum(i => MarkReturned(i, DateTime.Today));
        _context.SaveChanges();

        TempData["Success"] = totalFine > 0
            ? $"Đã trả {pending.Count} cuốn. Tổng phạt trả trễ: {totalFine:N0} ₫."
            : $"Đã trả {pending.Count} cuốn.";
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Đánh dấu đã trả, cộng lại số bản trong kho, chốt tiền phạt trả trễ.</summary>
    private decimal MarkReturned(LoanItem item, DateTime returnDate)
    {
        item.ReturnedDate = returnDate;
        item.FineAmount = item.LateDays(returnDate) * FinePerDay;
        item.Book.Stock += 1;
        return item.FineAmount;
    }

    private Loan? LoadLoan(int id, bool track = false)
    {
        var query = _context.Loans
            .Include(l => l.User)
            .Include(l => l.Items).ThenInclude(i => i.Book).ThenInclude(b => b.Author)
            .AsQueryable();

        if (!track)
        {
            query = query.AsNoTracking();
        }

        return query.FirstOrDefault(l => l.Id == id);
    }

    private void Validate(LoanFormViewModel model)
    {
        if (model.DueDate.Date < model.BorrowDate.Date)
        {
            ModelState.AddModelError(nameof(model.DueDate), "Hạn trả phải từ ngày mượn trở đi.");
        }

        if (model.UserId > 0)
        {
            var user = _context.Users.AsNoTracking().FirstOrDefault(u => u.Id == model.UserId);
            if (user == null || !user.is_active)
            {
                ModelState.AddModelError(nameof(model.UserId), "Người mượn không tồn tại hoặc đã bị khóa.");
            }
            else if (_context.LoanItems.Any(i => i.Loan.UserId == model.UserId
                                                 && i.ReturnedDate == null
                                                 && i.Loan.DueDate < DateTime.Today))
            {
                ModelState.AddModelError(nameof(model.UserId), "Người này đang có sách quá hạn chưa trả, cần trả trước khi mượn thêm.");
            }
        }

        if (model.BookIds.Count == 0)
        {
            ModelState.AddModelError(nameof(model.BookIds), "Vui lòng chọn ít nhất 1 cuốn sách.");
        }
        else if (model.BookIds.Count > MaxBooks)
        {
            ModelState.AddModelError(nameof(model.BookIds), $"Mỗi phiếu mượn tối đa {MaxBooks} cuốn.");
        }
        else
        {
            // Sách phải đang cho mượn và còn bản trong kho tại thời điểm lưu
            var available = _context.Books
                .Where(b => model.BookIds.Contains(b.Id) && b.IsActive && b.Stock > 0)
                .Select(b => b.Id)
                .ToList();

            if (available.Count != model.BookIds.Count)
            {
                ModelState.AddModelError(nameof(model.BookIds), "Có sách đã hết hoặc không còn cho mượn, vui lòng chọn lại.");
            }
        }
    }

    private LoanFormViewModel LoadOptions(LoanFormViewModel model)
    {
        model.MaxBooks = MaxBooks;

        model.Users = _context.Users.AsNoTracking()
            .Where(u => u.is_active)
            .OrderBy(u => u.name)
            .Select(u => new SelectListItem(u.name + " (" + u.email + ")", u.Id.ToString()))
            .ToList();

        model.Books = _context.Books.AsNoTracking()
            .Where(b => b.IsActive && b.Stock > 0)
            .OrderBy(b => b.Title)
            .Select(b => new AvailableBookRow(b.Id, b.Title, b.Author.Name, b.Stock, b.ImageUrl))
            .ToList();

        return model;
    }
}
