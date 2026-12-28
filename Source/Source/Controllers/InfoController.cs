using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;

namespace Source.Controllers;

// Các trang thông tin công khai: nội dung nằm trong Views/Info, đường dẫn trong Constants/InfoPages.cs.
[AllowAnonymous]
public class InfoController : Controller
{
    [HttpGet(InfoPages.About)]
    public IActionResult About() => View();

    [HttpGet(InfoPages.Employers)]
    public IActionResult Employers() => View();

    [HttpGet(InfoPages.Faq)]
    public IActionResult Faq() => View();

    [HttpGet(InfoPages.Contact)]
    public IActionResult Contact() => View();

    [HttpGet(InfoPages.Terms)]
    public IActionResult Terms() => View();

    [HttpGet(InfoPages.Privacy)]
    public IActionResult Privacy() => View();
}
