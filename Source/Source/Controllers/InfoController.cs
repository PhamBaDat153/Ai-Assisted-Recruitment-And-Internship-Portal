using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Utilities;

namespace Source.Controllers;

// Các trang thông tin công khai: nội dung nằm trong Views/Info, đường dẫn trong Constants/InfoPages.cs.
[AllowAnonymous]
public class InfoController : Controller
{
    // Trang Về chúng tôi (nội dung tĩnh nằm trong view).
    [HttpGet(InfoPages.About)]
    public IActionResult About()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Trang giới thiệu cho nhà tuyển dụng (nội dung tĩnh).
    [HttpGet(InfoPages.Employers)]
    public IActionResult Employers()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Trang câu hỏi thường gặp (nội dung tĩnh).
    [HttpGet(InfoPages.Faq)]
    public IActionResult Faq()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Trang liên hệ (nội dung tĩnh).
    [HttpGet(InfoPages.Contact)]
    public IActionResult Contact()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Trang điều khoản sử dụng (nội dung tĩnh).
    [HttpGet(InfoPages.Terms)]
    public IActionResult Terms()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Trang chính sách bảo mật (nội dung tĩnh).
    [HttpGet(InfoPages.Privacy)]
    public IActionResult Privacy()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
