using Microsoft.AspNetCore.Mvc;

namespace Source.Controllers;

// Bảng điều khiển Nhà tuyển dụng. Layout: Views/Shared/_EmployerLayout.cshtml
// TODO: thêm [Authorize(Roles = "Employer")] khi đã có AccountController / trang đăng nhập.
public class EmployerDashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
