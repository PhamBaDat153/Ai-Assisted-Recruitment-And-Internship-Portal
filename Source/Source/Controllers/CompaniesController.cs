using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Services.Interfaces;

namespace Source.Controllers;

// Danh sách công ty công khai. Hồ sơ công ty của nhà tuyển dụng nằm ở CompanyController.
[AllowAnonymous]
public class CompaniesController(ILandingPageService landingPage) : Controller
{
    // GET: /Companies?page=1
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1) => View(await landingPage.GetCompanyDirectoryAsync(page));
}
