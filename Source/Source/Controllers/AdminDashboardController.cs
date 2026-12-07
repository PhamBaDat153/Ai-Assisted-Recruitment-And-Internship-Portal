using Microsoft.AspNetCore.Mvc;

namespace Source.Controllers;

// Bảng điều khiển Admin. Layout: Views/Shared/_AdminLayout.cshtml
// TODO: thêm [Authorize(Roles = "Admin")] khi đã có AccountController / trang đăng nhập.
public class AdminDashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
