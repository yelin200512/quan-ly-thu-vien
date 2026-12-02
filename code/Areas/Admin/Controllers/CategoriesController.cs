using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyDotnetProject.Areas.Admin.Models;
using MyDotnetProject.Data;
using MyDotnetProject.Models.Library;

namespace MyDotnetProject.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "admin")]
public class CategoriesController : Controller
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(string? search)
    {
        ViewData["Title"] = "Danh mục sách";
        ViewData["Search"] = search;

        var query = _context.Categories.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(c => c.Name.Contains(search));
        }

        ViewData["BookCounts"] = _context.Books
            .GroupBy(b => b.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionary(x => x.Key, x => x.Count);

        return View(query.OrderBy(c => c.Name).ToList());
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm danh mục";
        return View(new CategoryFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(CategoryFormViewModel model)
    {
        ViewData["Title"] = "Thêm danh mục";

        if (_context.Categories.Any(c => c.Name == model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), "Tên danh mục đã tồn tại");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Categories.Add(new Category
        {
            Name = model.Name.Trim(),
            Description = model.Description,
        });
        _context.SaveChanges();

        TempData["Success"] = "Đã thêm danh mục thành công.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var category = _context.Categories.Find(id);
        if (category == null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Sửa danh mục";
        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, CategoryFormViewModel model)
    {
        ViewData["Title"] = "Sửa danh mục";

        if (id != model.Id)
        {
            return BadRequest();
        }

        var category = _context.Categories.Find(id);
        if (category == null)
        {
            return NotFound();
        }

        if (_context.Categories.Any(c => c.Name == model.Name && c.Id != id))
        {
            ModelState.AddModelError(nameof(model.Name), "Tên danh mục đã tồn tại");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        category.Name = model.Name.Trim();
        category.Description = model.Description;
        _context.SaveChanges();

        TempData["Success"] = "Đã cập nhật danh mục thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var category = _context.Categories.Find(id);
        if (category == null)
        {
            return NotFound();
        }

        var bookCount = _context.Books.Count(b => b.CategoryId == id);
        if (bookCount > 0)
        {
            TempData["Error"] = $"Không thể xóa danh mục \"{category.Name}\" vì đang có {bookCount} sách.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categories.Remove(category);
        _context.SaveChanges();

        TempData["Success"] = "Đã xóa danh mục thành công.";
        return RedirectToAction(nameof(Index));
    }
}
