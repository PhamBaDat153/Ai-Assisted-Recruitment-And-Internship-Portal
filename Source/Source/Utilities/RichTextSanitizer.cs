using System.Net;
using System.Text.RegularExpressions;
using Ganss.Xss;

namespace Source.Utilities
{
    /// <summary>
    /// Lọc an toàn nội dung HTML từ trình soạn thảo rich text (Quill)
    /// và hỗ trợ hiển thị tương thích ngược với dữ liệu văn bản thuần cũ.
    /// </summary>
    public static class RichTextSanitizer
    {
        private static readonly HtmlSanitizer Sanitizer = BuildSanitizer();

        private static readonly Regex HtmlTagPattern = new(
            @"<\s*/?\s*(p|br|ul|ol|li|strong|b|em|i|u|s|strike|h[1-6]|blockquote|a)(\s|>|/)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex StripTagsPattern = new(
            "<[^>]+>",
            RegexOptions.Compiled);

        private static HtmlSanitizer BuildSanitizer()
        {
            var sanitizer = new HtmlSanitizer();

            sanitizer.AllowedTags.Clear();
            string[] allowedTags =
            {
                "p", "br", "strong", "b", "em", "i", "u", "s", "strike",
                "h2", "h3", "h4", "ul", "ol", "li", "blockquote", "a"
            };
            foreach (var tag in allowedTags)
            {
                sanitizer.AllowedTags.Add(tag);
            }

            sanitizer.AllowedAttributes.Clear();
            sanitizer.AllowedAttributes.Add("href");
            sanitizer.AllowedAttributes.Add("target");
            sanitizer.AllowedAttributes.Add("rel");
            sanitizer.AllowedAttributes.Add("class");

            // Chỉ giữ các class căn lề và thụt lề của Quill
            sanitizer.AllowedClasses.Clear();
            string[] allowedClasses =
            {
                "ql-align-center", "ql-align-right", "ql-align-justify",
                "ql-indent-1", "ql-indent-2", "ql-indent-3", "ql-indent-4"
            };
            foreach (var cls in allowedClasses)
            {
                sanitizer.AllowedClasses.Add(cls);
            }

            // Chặn inline style (tránh chữ đen/nền trắng từ Word làm hỏng Dark mode)
            sanitizer.AllowedCssProperties.Clear();

            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedSchemes.Add("http");
            sanitizer.AllowedSchemes.Add("https");
            sanitizer.AllowedSchemes.Add("mailto");

            return sanitizer;
        }

        /// <summary>
        /// Kiểm tra nội dung có chữ thật hay chỉ toàn thẻ rỗng (vd: "&lt;p&gt;&lt;br&gt;&lt;/p&gt;", "&nbsp;").
        /// </summary>
        public static bool HasVisibleText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return false;
            }

            string text = StripTagsPattern.Replace(html, " ");
            text = WebUtility.HtmlDecode(text).Replace('\u00A0', ' ');
            return !string.IsNullOrWhiteSpace(text);
        }

        /// <summary>
        /// Lọc HTML trước khi lưu vào DB. Nếu rỗng (không có chữ thật) thì trả về chuỗi rỗng.
        /// </summary>
        public static string Sanitize(string? input)
        {
            if (!HasVisibleText(input))
            {
                return string.Empty;
            }

            string raw = input!.Trim();
            if (!HtmlTagPattern.IsMatch(raw))
            {
                return raw;
            }

            return Sanitizer.Sanitize(raw).Trim();
        }

        /// <summary>
        /// Chuyển dữ liệu từ DB thành HTML an toàn để hiển thị bằng @Html.Raw(...)
        /// hoặc nạp lại vào Quill ở trang Edit.
        /// </summary>
        public static string ToSafeDisplayHtml(string? content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return string.Empty;
            }

            if (HtmlTagPattern.IsMatch(content))
            {
                return Sanitizer.Sanitize(content);
            }

            // Dữ liệu văn bản thuần cũ (SeedData hoặc tin tạo trước khi có editor)
            string encoded = WebUtility.HtmlEncode(content.Trim());
            return encoded.Replace("\r\n", "\n").Replace("\n", "<br />");
        }
    }
}