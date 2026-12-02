using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyDotnetProject.Areas.Admin.Models;
using MyDotnetProject.Data;
using MyDotnetProject.Models.Library;
using MyDotnetProject.Services;

namespace MyDotnetProject.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "admin")]
public class AuthorsController : Controller
{
    private const string ImageFolder = "authors";

    private readonly AppDbContext _context;
    private readonly IImageStorage _images;

    public AuthorsController(AppDbContext context, IImageStorage images)
    {
        _context = context;
        _images = images;
    }

    public IActionResult Index(string? search)
    {
        ViewData["Title"] = "Tác giả";
        ViewData["Search"] = search;

        var query = _context.Authors.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(a => a.Name.Contains(search) || (a.Nationality != null && a.Nationality.Contains(search)));
        }

        ViewData["BookCounts"] = _context.Books
            .GroupBy(b => b.AuthorId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionary(x => x.Key, x => x.Count);

        return View(query.OrderBy(a => a.Name).ToList());
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm tác giả";
        return View(new AuthorFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(AuthorFormViewModel model)
    {
        ViewData["Title"] = "Thêm tác giả";
        ValidateImage(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var author = new Author
        {
            Name = model.Name.Trim(),
            Nationality = model.Nationality,
            BirthYear = model.BirthYear,
            Bio = model.Bio,
            ImageUrl = model.ImageFile is { Length: > 0 } ? _images.Save(model.ImageFile, ImageFolder) : null,
        };

        _context.Authors.Add(author);
        _context.SaveChanges();

        TempData["Success"] = "Đã thêm tác giả thành công.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var author = _context.Authors.Find(id);
        if (author == null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Sửa tác giả";
        return View(new AuthorFormViewModel
        {
            Id = author.Id,
            Name = author.Name,
            Nationality = author.Nationality,
            BirthYear = author.BirthYear,
            Bio = author.Bio,
            ImageUrl = author.ImageUrl,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, AuthorFormViewModel model)
    {
        ViewData["Title"] = "Sửa tác giả";

        if (id != model.Id)
        {
            return BadRequest();
        }

        var author = _context.Authors.Find(id);
        if (author == null)
        {
            return NotFound();
        }

        ValidateImage(model);

        if (!ModelState.IsValid)
        {
            model.ImageUrl = author.ImageUrl;
            return View(model);
        }

        author.Name = model.Name.Trim();
        author.Nationality = model.Nationality;
        author.BirthYear = model.BirthYear;
        author.Bio = model.Bio;

        var oldImage = author.ImageUrl;
        if (model.ImageFile is { Length: > 0 })
        {
            author.ImageUrl = _images.Save(model.ImageFile, ImageFolder);
        }
        else if (model.RemoveImage)
        {
            author.ImageUrl = null;
        }

        _context.SaveChanges();

        if (oldImage != author.ImageUrl)
        {
            _images.Delete(oldImage);
        }

        TempData["Success"] = "Đã cập nhật tác giả thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var author = _context.Authors.Find(id);
        if (author == null)
        {
            return NotFound();
        }

        var bookCount = _context.Books.Count(b => b.AuthorId == id);
        if (bookCount > 0)
        {
            TempData["Error"] = $"Không thể xóa tác giả \"{author.Name}\" vì đang có {bookCount} sách.";
            return RedirectToAction(nameof(Index));
        }

        var image = author.ImageUrl;
        _context.Authors.Remove(author);
        _context.SaveChanges();
        _images.Delete(image);

        TempData["Success"] = "Đã xóa tác giả thành công.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidateImage(AuthorFormViewModel model)
    {
        var error = _images.Validate(model.ImageFile);
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.ImageFile), error);
        }
    }
}
