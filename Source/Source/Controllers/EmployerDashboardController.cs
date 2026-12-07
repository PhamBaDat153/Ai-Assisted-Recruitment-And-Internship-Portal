using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Source.Controllers;

// Bảng điều khiển Nhà tuyển dụng. Layout: Views/Shared/_EmployerLayout.cshtml
// Dùng "EmployerOnly" (không phải "ApprovedEmployer"): NTD mới chưa có công ty vẫn cần vào đây
// để thấy trạng thái và đường dẫn hoàn tất hồ sơ công ty. Các controller đăng tin / xem ứng viên
// sau này dùng [Authorize(Policy = "ApprovedEmployer")].
[Authorize(Policy = "EmployerOnly")]
public class EmployerDashboardController(ILogger<EmployerDashboardController> logger) : Controller
{
    public IActionResult Index()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở bảng điều khiển nhà tuyển dụng");
            return RedirectToAction("Error", "LandingPage");
        }
    }
}
