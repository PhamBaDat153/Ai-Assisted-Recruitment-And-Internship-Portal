using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

// Danh sách công ty công khai. Hồ sơ công ty của nhà tuyển dụng nằm ở CompanyController.
[AllowAnonymous]
public class CompaniesController(ILandingPageService landingPage) : Controller
{
    // GET: /Companies?page=1
    // Cách chạy: lấy một trang công ty đã xác minh, công ty nhiều tin đang tuyển xếp trước.
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        try
        {
            return View(await landingPage.GetCompanyDirectoryAsync(page));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
