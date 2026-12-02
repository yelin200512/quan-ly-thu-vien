using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyDotnetProject.Areas.Admin.Models;
using MyDotnetProject.Data;
using MyDotnetProject.Models.Library;
using MyDotnetProject.Services;

namespace MyDotnetProject.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "admin")]
public class PublishersController : Controller
{
    private const string ImageFolder = "publishers";

    private readonly AppDbContext _context;
    private readonly IImageStorage _images;

    public PublishersController(AppDbContext context, IImageStorage images)
    {
        _context = context;
        _images = images;
    }

    public IActionResult Index(string? search)
    {
        ViewData["Title"] = "Nhà xuất bản";
        ViewData["Search"] = search;

        var query = _context.Publishers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Name.Contains(search));
        }

        ViewData["BookCounts"] = _context.Books
            .GroupBy(b => b.PublisherId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionary(x => x.Key, x => x.Count);

        return View(query.OrderBy(p => p.Name).ToList());
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm nhà xuất bản";
        return View(new PublisherFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(PublisherFormViewModel model)
    {
        ViewData["Title"] = "Thêm nhà xuất bản";
        Validate(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var publisher = new Publisher
        {
            Name = model.Name.Trim(),
            Address = model.Address,
            Phone = model.Phone,
            Email = model.Email,
            Website = model.Website,
            ImageUrl = model.ImageFile is { Length: > 0 } ? _images.Save(model.ImageFile, ImageFolder) : null,
        };

        _context.Publishers.Add(publisher);
        _context.SaveChanges();

        TempData["Success"] = "Đã thêm nhà xuất bản thành công.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var publisher = _context.Publishers.Find(id);
        if (publisher == null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Sửa nhà xuất bản";
        return View(new PublisherFormViewModel
        {
            Id = publisher.Id,
            Name = publisher.Name,
            Address = publisher.Address,
            Phone = publisher.Phone,
            Email = publisher.Email,
            Website = publisher.Website,
            ImageUrl = publisher.ImageUrl,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, PublisherFormViewModel model)
    {
        ViewData["Title"] = "Sửa nhà xuất bản";

        if (id != model.Id)
        {
            return BadRequest();
        }

        var publisher = _context.Publishers.Find(id);
        if (publisher == null)
        {
            return NotFound();
        }

        Validate(model);

        if (!ModelState.IsValid)
        {
            model.ImageUrl = publisher.ImageUrl;
            return View(model);
        }

        publisher.Name = model.Name.Trim();
        publisher.Address = model.Address;
        publisher.Phone = model.Phone;
        publisher.Email = model.Email;
        publisher.Website = model.Website;

        var oldImage = publisher.ImageUrl;
        if (model.ImageFile is { Length: > 0 })
        {
            publisher.ImageUrl = _images.Save(model.ImageFile, ImageFolder);
        }
        else if (model.RemoveImage)
        {
            publisher.ImageUrl = null;
        }

        _context.SaveChanges();

        if (oldImage != publisher.ImageUrl)
        {
            _images.Delete(oldImage);
        }

        TempData["Success"] = "Đã cập nhật nhà xuất bản thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var publisher = _context.Publishers.Find(id);
        if (publisher == null)
        {
            return NotFound();
        }

        var bookCount = _context.Books.Count(b => b.PublisherId == id);
        if (bookCount > 0)
        {
            TempData["Error"] = $"Không thể xóa nhà xuất bản \"{publisher.Name}\" vì đang có {bookCount} sách.";
            return RedirectToAction(nameof(Index));
        }

        var image = publisher.ImageUrl;
        _context.Publishers.Remove(publisher);
        _context.SaveChanges();
        _images.Delete(image);

        TempData["Success"] = "Đã xóa nhà xuất bản thành công.";
        return RedirectToAction(nameof(Index));
    }

    private void Validate(PublisherFormViewModel model)
    {
        if (_context.Publishers.Any(p => p.Name == model.Name && p.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), "Tên nhà xuất bản đã tồn tại");
        }

        var error = _images.Validate(model.ImageFile);
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.ImageFile), error);
        }
    }
}
