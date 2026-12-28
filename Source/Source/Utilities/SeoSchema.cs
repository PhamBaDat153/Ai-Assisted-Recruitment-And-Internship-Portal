using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;

namespace Source.Utilities
{
    /// <summary>
    /// Dữ liệu có cấu trúc (schema.org) để công cụ tìm kiếm hiểu nội dung trang.
    /// Chỉ khai báo những gì người xem cũng thấy trên trang.
    /// </summary>
    public static class SeoSchema
    {
        private const string Context = "https://schema.org";

        // Bỏ các trường null để JSON-LD không có giá trị rỗng.
        private static Dictionary<string, object> Node(string type, params (string Key, object? Value)[] fields)
        {
            Dictionary<string, object> node = new() { ["@type"] = type };
            foreach ((string key, object? value) in fields)
            {
                if (value != null)
                {
                    node[key] = value;
                }
            }
            return node;
        }

        private static Dictionary<string, object> Root(Dictionary<string, object> node)
        {
            node["@context"] = Context;
            return node;
        }

        public static object Organization(string baseUrl) => Root(Node("Organization",
            ("name", SeoHelper.SiteName),
            ("url", baseUrl + "/"),
            ("logo", baseUrl + "/themes/user/images/brand/icon-192.png")));

        public static object WebSite(string baseUrl) => Root(Node("WebSite",
            ("name", SeoHelper.SiteName),
            ("url", baseUrl + "/"),
            ("inLanguage", "vi")));

        public static object Breadcrumb(string baseUrl, params (string Name, string Path)[] items) => Root(Node("BreadcrumbList",
            ("itemListElement", items.Select((item, index) => Node("ListItem",
                ("position", index + 1),
                ("name", item.Name),
                ("item", baseUrl + item.Path))).ToList())));

        public static object Faq(IEnumerable<FaqItem> items) => Root(Node("FAQPage",
            ("mainEntity", items.Select(item => Node("Question",
                ("name", item.Question),
                ("acceptedAnswer", Node("Answer", ("text", item.Answer))))).ToList())));

        // Tin tuyển dụng theo chuẩn JobPosting của Google. Chỉ dùng cho tin còn nhận hồ sơ.
        public static object JobPosting(PublicJobDetailViewModel model, string url)
        {
            JobPosting posting = model.Posting;
            bool isRemote = posting.WorkMode == WorkModes.Remote;
            string description = string.Concat(
                RichTextSanitizer.ToSafeDisplayHtml(model.Content.Description),
                RichTextSanitizer.ToSafeDisplayHtml(model.Content.Requirements),
                RichTextSanitizer.ToSafeDisplayHtml(model.Content.Benefits));

            return Root(Node("JobPosting",
                ("title", model.Content.Title),
                ("description", description),
                ("url", url),
                ("identifier", Node("PropertyValue", ("name", SeoHelper.SiteName), ("value", posting.Id.ToString()))),
                ("datePosted", VietnamTime.FromUtc(posting.PublishedAt ?? posting.CreatedAt).ToString("yyyy-MM-dd")),
                ("validThrough", posting.ApplicationDeadline.ToString("yyyy-MM-dd") + "T23:59:59+07:00"),
                ("employmentType", posting.JobType switch
                {
                    JobTypes.Internship => "INTERN",
                    JobTypes.FullTime => "FULL_TIME",
                    JobTypes.PartTime => "PART_TIME",
                    _ => null
                }),
                ("totalJobOpenings", (int)posting.Headcount),
                ("directApply", true),
                ("hiringOrganization", Node("Organization",
                    ("name", model.CompanyDisplayName),
                    ("sameAs", NullIfEmpty(model.Company.Website)),
                    ("logo", NullIfEmpty(model.Company.LogoUrl)))),
                ("jobLocation", isRemote ? null : Node("Place", ("address", Node("PostalAddress",
                    ("streetAddress", NullIfEmpty(posting.StreetAddress)),
                    ("addressLocality", posting.WardCodeNavigation?.Name),
                    ("addressRegion", posting.ProvinceCodeNavigation?.Name),
                    ("addressCountry", "VN"))))),
                ("jobLocationType", isRemote ? "TELECOMMUTE" : null),
                ("applicantLocationRequirements", isRemote ? Node("Country", ("name", "Vietnam")) : null),
                ("baseSalary", Salary(posting))));
        }

        private static object? Salary(JobPosting posting)
        {
            string? unit = posting.SalaryPeriod switch
            {
                JobPostingOptionCodes.SalaryPerMonth => "MONTH",
                JobPostingOptionCodes.SalaryPerHour => "HOUR",
                _ => null
            };
            if (unit == null || posting.IsSalaryNegotiable || (posting.SalaryMin == null && posting.SalaryMax == null))
            {
                return null;
            }
            return Node("MonetaryAmount",
                ("currency", "VND"),
                ("value", Node("QuantitativeValue",
                    ("minValue", posting.SalaryMin),
                    ("maxValue", posting.SalaryMax),
                    ("unitText", unit))));
        }

        private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
