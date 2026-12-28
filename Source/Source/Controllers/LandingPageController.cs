using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.Controllers;

// Trang công khai (khách, sinh viên). Layout: Views/Shared/_LandingLayout.cshtml
// [AllowAnonymous]: vẫn mở cho khách nếu sau này bật fallback policy bắt đăng nhập mọi trang.
[AllowAnonymous]
public class LandingPageController(ILandingPageService landingPage, ILogger<LandingPageController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        try
        {
            Guid? studentUserId = User.IsInRole(AppRoles.Student)
                && Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)
                ? userId
                : null;
            return View(await landingPage.GetAsync(studentUserId, User.Identity?.IsAuthenticated == true));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi mở trang chủ");
            return RedirectToAction(nameof(Error));
        }
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        try
        {
            return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
        catch (Exception ex)
        {
            // Chính trang lỗi cũng lỗi -> trả chữ thuần, KHÔNG chuyển hướng (tránh vòng lặp).
            logger.LogError(ex, "Lỗi khi hiển thị trang lỗi");
            return Content("Đã có lỗi xảy ra. Vui lòng thử lại sau.");
        }
    }
}
