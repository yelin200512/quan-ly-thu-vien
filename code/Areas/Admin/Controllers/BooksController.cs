using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyDotnetProject.Areas.Admin.Models;
using MyDotnetProject.Data;
using MyDotnetProject.Models.Library;
using MyDotnetProject.Services;

namespace MyDotnetProject.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "admin")]
public class BooksController : Controller
{
    private const string ImageFolder = "books";
    private const int PageSize = 10;

    private readonly AppDbContext _context;
    private readonly IImageStorage _images;

    public BooksController(AppDbContext context, IImageStorage images)
    {
        _context = context;
        _images = images;
    }

    public IActionResult Index(string? search, int? categoryId, int page = 1)
    {
        ViewData["Title"] = "Quản lý sách";
        ViewData["Search"] = search;
        ViewData["CategoryId"] = categoryId;

        var query = _context.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(b => b.Title.Contains(search) || (b.Isbn != null && b.Isbn.Contains(search)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(b => b.CategoryId == categoryId.Value);
        }

        var total = query.Count();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var books = query
            .Include(b => b.Category)
            .Include(b => b.Author)
            .Include(b => b.Publisher)
            .OrderByDescending(b => b.CreatedAt)
            .ThenByDescending(b => b.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        ViewData["Page"] = page;
        ViewData["TotalPages"] = totalPages;
        ViewData["Total"] = total;
        ViewData["Categories"] = _context.Categories.OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString(), categoryId == c.Id)).ToList();

        return View(books);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm sách";
        return View(LoadOptions(new BookFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(BookFormViewModel model)
    {
        ViewData["Title"] = "Thêm sách";
        Validate(model);

        if (!ModelState.IsValid)
        {
            return View(LoadOptions(model));
        }

        var book = new Book
        {
            ImageUrl = model.ImageFile is { Length: > 0 } ? _images.Save(model.ImageFile, ImageFolder) : null,
        };
        Apply(book, model);

        _context.Books.Add(book);
        _context.SaveChanges();

        TempData["Success"] = "Đã thêm sách thành công.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var book = _context.Books.Find(id);
        if (book == null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Sửa sách";
        return View(LoadOptions(new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            Isbn = book.Isbn,
            CategoryId = book.CategoryId,
            AuthorId = book.AuthorId,
            PublisherId = book.PublisherId,
            Stock = book.Stock,
            PublishYear = book.PublishYear,
            Pages = book.Pages,
            Description = book.Description,
            IsActive = book.IsActive,
            ImageUrl = book.ImageUrl,
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, BookFormViewModel model)
    {
        ViewData["Title"] = "Sửa sách";

        if (id != model.Id)
        {
            return BadRequest();
        }

        var book = _context.Books.Find(id);
        if (book == null)
        {
            return NotFound();
        }

        Validate(model);

        if (!ModelState.IsValid)
        {
            model.ImageUrl = book.ImageUrl;
            return View(LoadOptions(model));
        }

        Apply(book, model);

        var oldImage = book.ImageUrl;
        if (model.ImageFile is { Length: > 0 })
        {
            book.ImageUrl = _images.Save(model.ImageFile, ImageFolder);
        }
        else if (model.RemoveImage)
        {
            book.ImageUrl = null;
        }

        _context.SaveChanges();

        if (oldImage != book.ImageUrl)
        {
            _images.Delete(oldImage);
        }

        TempData["Success"] = "Đã cập nhật sách thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var book = _context.Books.Find(id);
        if (book == null)
        {
            return NotFound();
        }

        if (_context.LoanItems.Any(i => i.BookId == id))
        {
            TempData["Error"] = $"Không thể xóa sách \"{book.Title}\" vì đã có lịch sử mượn. Hãy bỏ chọn \"Cho mượn\" để ngừng cho mượn thay vì xóa.";
            return RedirectToAction(nameof(Index));
        }

        var image = book.ImageUrl;
        _context.Books.Remove(book);
        _context.SaveChanges();
        _images.Delete(image);

        TempData["Success"] = "Đã xóa sách thành công.";
        return RedirectToAction(nameof(Index));
    }

    private void Validate(BookFormViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.Isbn) && _context.Books.Any(b => b.Isbn == model.Isbn && b.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Isbn), "ISBN này đã tồn tại");
        }

        // Id gửi từ form phải tồn tại thật, tránh lỗi khóa ngoại
        if (model.CategoryId > 0 && !_context.Categories.Any(c => c.Id == model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Danh mục không tồn tại");
        }
        if (model.AuthorId > 0 && !_context.Authors.Any(a => a.Id == model.AuthorId))
        {
            ModelState.AddModelError(nameof(model.AuthorId), "Tác giả không tồn tại");
        }
        if (model.PublisherId > 0 && !_context.Publishers.Any(p => p.Id == model.PublisherId))
        {
            ModelState.AddModelError(nameof(model.PublisherId), "Nhà xuất bản không tồn tại");
        }

        var error = _images.Validate(model.ImageFile);
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.ImageFile), error);
        }
    }

    private static void Apply(Book book, BookFormViewModel model)
    {
        book.Title = model.Title.Trim();
        book.Isbn = string.IsNullOrWhiteSpace(model.Isbn) ? null : model.Isbn.Trim();
        book.CategoryId = model.CategoryId;
        book.AuthorId = model.AuthorId;
        book.PublisherId = model.PublisherId;
        book.Stock = model.Stock;
        book.PublishYear = model.PublishYear;
        book.Pages = model.Pages;
        book.Description = model.Description;
        book.IsActive = model.IsActive;
        book.UpdatedAt = DateTime.UtcNow;
    }

    private BookFormViewModel LoadOptions(BookFormViewModel model)
    {
        model.Categories = _context.Categories.OrderBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
        model.Authors = _context.Authors.OrderBy(a => a.Name)
            .Select(a => new SelectListItem(a.Name, a.Id.ToString())).ToList();
        model.Publishers = _context.Publishers.OrderBy(p => p.Name)
            .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToList();
        return model;
    }
}
