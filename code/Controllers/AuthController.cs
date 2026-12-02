using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyDotnetProject.Data;
using MyDotnetProject.Models.User;

namespace MyDotnetProject.Controllers;

[AllowAnonymous]
public class AuthController : Controller
{
    private readonly AppDbContext _context;

    public AuthController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Register()
    {
        return View();
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> LoginForm(string email, string password)
    {
        var user = _context.Users.FirstOrDefault(u => u.email == email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.password))
        {
            ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
            return View("Index");
        }

        if (!user.is_active)
        {
            ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa.");
            return View("Index");
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.name),
            new Claim(ClaimTypes.Email, user.email),
            new Claim(ClaimTypes.Role, user.role),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (user.role == "admin")
        {
            return RedirectToAction("Index", "HomeAdmin", new { area = "Admin" });
        }

        return RedirectToAction("Index", "MyLoans");
    }

    [HttpPost]
    public IActionResult RegisterForm(string name, string email, string password)
    {
        var userExists = _context.Users.FirstOrDefault(u => u.email == email);

        if (userExists != null)
        {
            ModelState.AddModelError("", "Email này đã được sử dụng.");
            return View("Register");
        }

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
        var isFirstUser = !_context.Users.Any();

        var newUser = new Users
        {
            name = name,
            email = email,
            password = hashedPassword,
            role = isFirstUser ? "admin" : "user",
        };

        _context.Users.Add(newUser);
        _context.SaveChanges();

        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index");
    }
}
