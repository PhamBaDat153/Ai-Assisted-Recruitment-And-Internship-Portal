using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Source.Utilities
{
    /// <summary>
    /// Hàm dùng chung cho thẻ SEO: địa chỉ gốc, cắt mô tả, chữ thuần từ HTML, xuất JSON-LD.
    /// Trang khai báo qua ViewData: Title, MetaDescription, Canonical (đường dẫn), Robots, OgImage, OgType, Lang, Alternates, JsonLd.
    /// Thẻ được in ra ở Views/Shared/_SeoHead.cshtml.
    /// </summary>
    public static partial class SeoHelper
    {
        public const string SiteName = "UEF Network";
        public const string NoIndex = "noindex, follow";

        // Ưu tiên App:BaseUrl (tên miền thật); chưa cấu hình thì lấy theo địa chỉ đang truy cập.
        public static string BaseUrl(IConfiguration configuration, HttpRequest request)
        {
            string? configured = configuration["App:BaseUrl"]?.Trim();
            return string.IsNullOrWhiteSpace(configured)
                ? $"{request.Scheme}://{request.Host}{request.PathBase}"
                : configured.TrimEnd('/');
        }

        // Cắt ở ranh giới từ để mô tả không bị cụt chữ trên trang kết quả tìm kiếm.
        public static string Truncate(string text, int maxLength = 160)
        {
            text = Spaces().Replace(text, " ").Trim();
            if (text.Length <= maxLength)
            {
                return text;
            }
            int cut = text.LastIndexOf(' ', maxLength - 1);
            return text[..(cut > maxLength / 2 ? cut : maxLength - 1)].TrimEnd(',', '.', ';', ' ') + "…";
        }

        // "Thành phố Hồ Chí Minh" -> "Hồ Chí Minh": đúng cách người dùng gõ khi tìm kiếm.
        public static string PlaceName(string provinceName)
        {
            foreach (string prefix in new[] { "Thành phố ", "Tỉnh " })
            {
                if (provinceName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return provinceName[prefix.Length..];
                }
            }
            return provinceName;
        }

        // "Công ty Cổ phần Phần mềm Sao Khuê" -> "Phần mềm Sao Khuê": tiêu đề trang ngắn lại mà vẫn nhận ra công ty.
        public static string ShortCompanyName(string companyName)
        {
            foreach (string prefix in new[] { "Công ty Cổ phần ", "Công ty TNHH MTV ", "Công ty TNHH ", "Công ty " })
            {
                if (companyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return companyName[prefix.Length..];
                }
            }
            return companyName;
        }

        // Thêm tên trang vào cuối tiêu đề, trừ khi tiêu đề đã có hoặc sẽ dài quá mức công cụ tìm kiếm hiển thị.
        public static string FullTitle(string title) =>
            title.Contains(SiteName) || title.Length + SiteName.Length + 3 > 70 ? title : $"{title} | {SiteName}";

        // Bộ mã hóa mặc định của System.Text.Json đã thoát <, >, & nên chèn an toàn vào thẻ script.
        public static string ToJsonLd(object schema) => JsonSerializer.Serialize(schema);

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();
    }
}
