using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Source.Models;

namespace Source.Controllers;

// Trang công khai (khách, sinh viên). Layout: Views/Shared/_LandingLayout.cshtml
public class LandingPageController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
