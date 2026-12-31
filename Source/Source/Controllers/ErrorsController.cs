using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Models.ViewModels;
using Source.Utilities;

namespace Source.Controllers;

// Trang lỗi. Program.cs chạy lại request tới đây khi có mã lỗi hoặc exception.
// Request gốc có thể là POST nên action nhận mọi phương thức và không kiểm tra lại antiforgery token.
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class ErrorsController : Controller
{
    // Cách chạy: mã ngoài 400-599 coi là 404 -> request không cần HTML thì chỉ trả mã lỗi -> còn lại hiện trang 500 hoặc trang 4xx.
    [Route("/loi/{code:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Show(int code)
    {
        try
        {
            if (code is < 400 or > 599)
            {
                code = StatusCodes.Status404NotFound;
            }

            // Ảnh, CSS, JS hay fetch() bị lỗi chỉ cần mã lỗi, không cần cả trang HTML
            if (!Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                return new StatusCodeResult(code);
            }

            Response.StatusCode = code;
            return code >= 500
                ? View("Error", new ErrorViewModel { RequestId = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier })
                : View("ClientError", code);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
