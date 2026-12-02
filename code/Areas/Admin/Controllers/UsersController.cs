using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyDotnetProject.Areas.Admin.Models;
using MyDotnetProject.Data;
using MyDotnetProject.Models.User;

namespace MyDotnetProject.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "admin")]
public class UsersController : Controller
{
    private readonly AppDbContext _context;

    public UsersController(AppDbContext context)
    {
        _context = context;
    }

    private int? CurrentUserId
    {
        get
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(id, out var parsed) ? parsed : null;
        }
    }

    public IActionResult Index(string? search)
    {
        ViewData["Title"] = "Quản lý Users";

        var query = _context.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(u => u.name.Contains(search) || u.email.Contains(search));
        }

        var users = query.OrderByDescending(u => u.created_at).ToList();
        ViewData["Search"] = search;

        return View(users);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm User";
        return View(new UserFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(UserFormViewModel model)
    {
        ViewData["Title"] = "Thêm User";

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Vui lòng nhập mật khẩu");
        }

        if (_context.Users.Any(u => u.email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new Users
        {
            name = model.Name,
            email = model.Email,
            password = BCrypt.Net.BCrypt.HashPassword(model.Password),
            role = model.Role,
            is_active = model.IsActive,
        };

        _context.Users.Add(user);
        _context.SaveChanges();

        TempData["Success"] = "Đã thêm user thành công.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var user = _context.Users.Find(id);
        if (user == null)
        {
            return NotFound();
        }

        ViewData["Title"] = "Sửa User";

        var model = new UserFormViewModel
        {
            Id = user.Id,
            Name = user.name,
            Email = user.email,
            Role = user.role,
            IsActive = user.is_active,
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, UserFormViewModel model)
    {
        ViewData["Title"] = "Sửa User";

        if (id != model.Id)
        {
            return BadRequest();
        }

        var user = _context.Users.Find(id);
        if (user == null)
        {
            return NotFound();
        }

        if (_context.Users.Any(u => u.email == model.Email && u.Id != id))
        {
            ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng");
        }

        if (user.role == "admin" && model.Role != "admin" && CurrentUserId == user.Id)
        {
            ModelState.AddModelError(nameof(model.Role), "Bạn không thể tự hạ quyền của chính mình");
        }

        if (user.role == "admin" && model.Role != "admin" && _context.Users.Count(u => u.role == "admin") <= 1)
        {
            ModelState.AddModelError(nameof(model.Role), "Hệ thống phải có ít nhất 1 quản trị viên");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        user.name = model.Name;
        user.email = model.Email;
        user.role = model.Role;
        user.is_active = model.IsActive;
        user.updated_at = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            user.password = BCrypt.Net.BCrypt.HashPassword(model.Password);
        }

        _context.SaveChanges();

        TempData["Success"] = "Đã cập nhật user thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var user = _context.Users.Find(id);
        if (user == null)
        {
            return NotFound();
        }

        if (user.role == "admin" && _context.Users.Count(u => u.role == "admin") <= 1)
        {
            TempData["Error"] = "Không thể xóa quản trị viên cuối cùng.";
            return RedirectToAction(nameof(Index));
        }

        if (CurrentUserId == user.Id)
        {
            TempData["Error"] = "Bạn không thể tự xóa chính mình.";
            return RedirectToAction(nameof(Index));
        }

        if (_context.Loans.Any(l => l.UserId == id))
        {
            TempData["Error"] = "Không thể xóa user đã có phiếu mượn sách. Hãy khóa tài khoản thay vì xóa.";
            return RedirectToAction(nameof(Index));
        }

        _context.Users.Remove(user);
        _context.SaveChanges();

        TempData["Success"] = "Đã xóa user thành công.";
        return RedirectToAction(nameof(Index));
    }
}
