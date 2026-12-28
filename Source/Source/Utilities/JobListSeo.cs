using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;

namespace Source.Utilities
{
    /// <summary>
    /// Tiêu đề, mô tả và quy tắc lập chỉ mục cho trang danh sách việc làm (/Jobs).
    /// Ngành, tỉnh và loại hình có trang riêng trên công cụ tìm kiếm; kết quả theo từ khóa, tag, CV hay sắp xếp thì không,
    /// để tránh hàng loạt trang gần giống nhau.
    /// </summary>
    public sealed class JobListSeo
    {
        public string Heading { get; }
        public string Title { get; }
        public string Description { get; }
        public bool Indexable { get; }

        // Tham số giữ lại trên địa chỉ chuẩn (canonical), chưa gồm lang.
        private readonly string _query;

        public JobListSeo(PublicJobIndexViewModel model)
        {
            bool isEn = model.IsEnglish;
            Industry? industry = model.Industries.FirstOrDefault(item => item.Id == model.IndustryId);
            string? place = model.Provinces.FirstOrDefault(item => item.Code == model.ProvinceCode)?.Name;
            place = place == null ? null : SeoHelper.PlaceName(place);
            string? industryName = industry == null ? null : JobPostingLocalizationHelper.GetIndustryName(industry, model.Language);

            Heading = isEn ? EnglishHeading(model, industryName, place) : VietnameseHeading(model, industryName, place);
            Title = model.CurrentPage > 1 ? $"{Heading} - {(isEn ? "page" : "trang")} {model.CurrentPage}" : Heading;
            Description = isEn
                ? $"{model.TotalCount} openings from verified companies. Compare salaries and deadlines, filter by skill and location, then apply with your CV."
                : $"{Heading}: {model.TotalCount} tin từ doanh nghiệp đã xác minh. Xem mức lương, hạn nộp, yêu cầu kỹ năng và ứng tuyển bằng CV.";

            Indexable = model.TotalCount > 0
                && string.IsNullOrWhiteSpace(model.Keyword)
                && model.TagId == null
                && model.WorkMode == null
                && !model.MatchCv;

            List<string> query = new();
            if (industry != null) query.Add("industryId=" + industry.Id);
            if (place != null) query.Add("provinceCode=" + model.ProvinceCode);
            if (model.JobType != null) query.Add("jobType=" + model.JobType);
            if (model.CurrentPage > 1) query.Add("page=" + model.CurrentPage);
            _query = string.Join('&', query);
        }

        public string CanonicalPath(string language)
        {
            string query = language == LanguageCodes.English
                ? (_query.Length > 0 ? _query + "&lang=en" : "lang=en")
                : _query;
            return query.Length > 0 ? "/Jobs?" + query : "/Jobs";
        }

        private static string VietnameseHeading(PublicJobIndexViewModel model, string? industry, string? place)
        {
            if (model.MatchCv) return "Việc làm phù hợp với CV của bạn";
            if (!string.IsNullOrWhiteSpace(model.Keyword)) return $"Kết quả tìm việc “{model.Keyword}”";
            if (model.JobType == null && model.WorkMode == null && industry == null && place == null)
            {
                return "Tất cả việc làm và thực tập đang tuyển";
            }

            string heading = model.JobType switch
            {
                JobTypes.Internship => "Việc làm thực tập",
                JobTypes.FullTime => "Việc làm toàn thời gian",
                JobTypes.PartTime => "Việc làm bán thời gian",
                _ => "Việc làm"
            };
            if (model.WorkMode == WorkModes.Remote) heading += " từ xa";
            if (industry != null) heading += " ngành " + industry;
            if (place != null) heading += " tại " + place;
            return heading;
        }

        private static string EnglishHeading(PublicJobIndexViewModel model, string? industry, string? place)
        {
            if (model.MatchCv) return "Jobs that match your CV";
            if (!string.IsNullOrWhiteSpace(model.Keyword)) return $"Job results for “{model.Keyword}”";
            if (model.JobType == null && model.WorkMode == null && industry == null && place == null)
            {
                return "All open jobs and internships";
            }

            string heading = model.JobType switch
            {
                JobTypes.Internship => "Internships",
                JobTypes.FullTime => "Full-time jobs",
                JobTypes.PartTime => "Part-time jobs",
                _ => "Jobs"
            };
            if (model.WorkMode == WorkModes.Remote) heading = "Remote " + heading.ToLowerInvariant();
            if (industry != null) heading += " in " + industry;
            if (place != null) heading += (industry != null ? ", " : " in ") + place;
            return heading;
        }
    }
}
