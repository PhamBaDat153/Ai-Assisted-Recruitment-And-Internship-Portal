using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Source.Controllers;

// Bảng điều khiển Admin. Layout: Views/Shared/_AdminLayout.cshtml
// Gắn ở cấp class -> áp dụng cho mọi action. Chưa đăng nhập -> /Account/Login; sai vai trò -> /Account/AccessDenied.
[Authorize(Policy = "AdminOnly")]
public class AdminDashboardController(ILogger<AdminDashboardController> logger) : Controller
{
    public IActionResult Index()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở bảng điều khiển Admin");
            return RedirectToAction("Error", "LandingPage");
        }
    }
}
