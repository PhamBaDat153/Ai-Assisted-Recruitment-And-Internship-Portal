using System.Text.Json.Serialization;

namespace Source.Models.AI
{
    /// <summary>
    /// Kết quả AI so sánh một CV với một tin tuyển dụng.
    /// Điểm số lưu vào MatchingResults; toàn bộ nhận xét lưu dạng JSON vào AISuggestions (CVId + JobPostingId).
    /// </summary>
    public class CvJobMatchResult
    {
        // Mức độ phù hợp tổng 0-100.
        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("skillScore")]
        public int SkillScore { get; set; }

        [JsonPropertyName("experienceScore")]
        public int ExperienceScore { get; set; }

        [JsonPropertyName("educationScore")]
        public int EducationScore { get; set; }

        // 2-3 câu kết luận.
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;

        // Điểm CV đáp ứng tốt yêu cầu của tin.
        [JsonPropertyName("strengths")]
        public List<string> Strengths { get; set; } = new();

        // Yêu cầu của tin mà CV chưa đáp ứng / chưa thể hiện.
        [JsonPropertyName("gaps")]
        public List<string> Gaps { get; set; } = new();

        // Tên kỹ năng (trong danh sách kỹ năng của tin) mà CV có / còn thiếu.
        [JsonPropertyName("matchedSkills")]
        public List<string> MatchedSkills { get; set; } = new();

        [JsonPropertyName("missingSkills")]
        public List<string> MissingSkills { get; set; } = new();

        // Việc nên làm để tăng cơ hội với tin này (sửa CV, học thêm, nhấn mạnh dự án...).
        [JsonPropertyName("recommendations")]
        public List<string> Recommendations { get; set; } = new();
    }

    /// <summary>
    /// Dữ liệu đưa cho AI: nội dung CV, kỹ năng hồ sơ và thông tin tin tuyển dụng (đã bỏ thẻ HTML).
    /// </summary>
    public class CvJobMatchInput
    {
        public string CvText { get; init; } = string.Empty;

        // Kỹ năng sinh viên đã xác nhận trong hồ sơ, dạng "Tên (mức 1-5)".
        public List<string> ProfileSkills { get; init; } = new();

        public string JobTitle { get; init; } = string.Empty;
        public string CompanyName { get; init; } = string.Empty;
        public string JobType { get; init; } = string.Empty;
        public string WorkMode { get; init; } = string.Empty;
        public string ExperienceLevel { get; init; } = string.Empty;
        public string Location { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string Requirements { get; init; } = string.Empty;
        public string? Benefits { get; init; }

        // Kỹ năng của tin, dạng "Tên (bắt buộc, tối thiểu mức 3)".
        public List<string> JobSkills { get; init; } = new();
    }
}
