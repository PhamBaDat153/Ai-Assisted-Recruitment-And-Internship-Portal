using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

// Trang công khai (khách, sinh viên). Layout: Views/Shared/_LandingLayout.cshtml
// [AllowAnonymous]: vẫn mở cho khách nếu sau này bật fallback policy bắt đăng nhập mọi trang.
[AllowAnonymous]
public class LandingPageController(ILandingPageService landingPage, ILogger<LandingPageController> logger) : Controller
{
    // Trang chủ. Cách chạy: xác định sinh viên đang đăng nhập (nếu có) để gợi ý việc theo CV, rồi lấy số liệu từ DB.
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

    // Các controller chuyển tới đây khi bắt được lỗi. Mã tra cứu của request gốc đã mất sau khi chuyển hướng nên không hiện.
    // Cách chạy: đặt mã trạng thái 500 rồi hiện trang lỗi.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        try
        {
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            return View("Error", new ErrorViewModel());
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
