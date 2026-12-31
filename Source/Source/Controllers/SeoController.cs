using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

// robots.txt và sitemap.xml cho công cụ tìm kiếm.
[AllowAnonymous]
public class SeoController(ILandingPageService landingPage, IConfiguration configuration) : Controller
{
    private static readonly XNamespace Sitemaps = "http://www.sitemaps.org/schemas/sitemap/0.9";

    // Khu vực cần đăng nhập: không có gì để lập chỉ mục.
    private static readonly string[] PrivatePaths =
    {
        "/Admin", "/Employer", "/Company/", "/Company$", "/CV", "/StudentProfile", "/StudentApplications", "/Messages", "/Notifications", "/quang-cao/", "/loi/"
    };

    // Tạo robots.txt: chặn máy tìm kiếm ở khu vực cần đăng nhập và chỉ đường tới sitemap.
    [HttpGet("/robots.txt")]
    public IActionResult Robots()
    {
        try
        {
            StringBuilder text = new();
            text.Append("User-agent: *\n");
            foreach (string path in PrivatePaths)
            {
                text.Append("Disallow: ").Append(path).Append('\n');
            }
            text.Append("\nSitemap: ").Append(SeoHelper.BaseUrl(configuration, Request)).Append("/sitemap.xml\n");
            return Content(text.ToString(), "text/plain", Encoding.UTF8);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Tạo sitemap.xml: trang chính, trang thông tin, ngành, tỉnh và mọi tin đang mở. Trình duyệt được lưu tạm 1 giờ.
    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Sitemap()
    {
        try
        {
            string baseUrl = SeoHelper.BaseUrl(configuration, Request);
            LandingTopics topics = await landingPage.GetTopicsAsync();
            List<OpenJobLink> jobs = await landingPage.GetOpenJobLinksAsync();

            XElement Url(string path, DateTime? modified = null) => new(Sitemaps + "url",
                new XElement(Sitemaps + "loc", baseUrl + path),
                modified == null ? null : new XElement(Sitemaps + "lastmod", modified.Value.ToString("yyyy-MM-dd")));

            List<XElement> urls = new() { Url("/"), Url("/Jobs"), Url("/Companies") };
            urls.AddRange(InfoPages.All.Select(path => Url(path)));
            urls.AddRange(topics.Industries.Select(item => Url("/Jobs?industryId=" + item.Id)));
            urls.AddRange(topics.Provinces.Select(item => Url("/Jobs?provinceCode=" + item.Code)));
            urls.AddRange(jobs.Select(job => Url("/Jobs/Details/" + job.Id, job.ModifiedAt)));

            XDocument document = new(new XElement(Sitemaps + "urlset", urls));
            return Content("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" + document, "application/xml", Encoding.UTF8);
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }
}
