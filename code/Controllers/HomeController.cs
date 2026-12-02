using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyDotnetProject.Models;

namespace MyDotnetProject.Controllers;

public class HomeController : Controller
{
    // Không có trang chủ: vào "/" thì chuyển thẳng đến khu làm việc theo vai trò.
    // Chưa đăng nhập sẽ bị chuyển sang trang đăng nhập (chính sách mặc định yêu cầu đăng nhập).
    public IActionResult Index()
    {
        if (User.IsInRole("admin"))
        {
            return RedirectToAction("Index", "HomeAdmin", new { area = "Admin" });
        }

        return RedirectToAction("Index", "MyLoans");
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
