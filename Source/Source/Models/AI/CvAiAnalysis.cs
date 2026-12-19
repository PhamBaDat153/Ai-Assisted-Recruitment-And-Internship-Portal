using System.Text.Json.Serialization;

namespace Source.Models.AI
{
    /// <summary>
    /// Kết quả AI phân tích một CV. Lưu nguyên dạng JSON vào AISuggestions.SuggestionText
    /// để trang kết quả đọc lại; phần kỹ năng khớp danh mục được lưu riêng vào CVParsedSkills.
    /// </summary>
    public class CvAiAnalysis
    {
        // Tóm tắt hồ sơ (2-4 câu).
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;

        // Điểm chất lượng CV 0-100.
        [JsonPropertyName("overallScore")]
        public int OverallScore { get; set; }

        // Cấp bậc ước lượng: student | fresh_graduate | junior | middle_plus.
        [JsonPropertyName("experienceLevel")]
        public string ExperienceLevel { get; set; } = string.Empty;

        // Kỹ năng thuộc danh mục Skills của hệ thống.
        [JsonPropertyName("skills")]
        public List<CvAiSkill> Skills { get; set; } = new();

        // Kỹ năng có trong CV nhưng chưa có trong danh mục.
        [JsonPropertyName("otherSkills")]
        public List<string> OtherSkills { get; set; } = new();

        [JsonPropertyName("strengths")]
        public List<string> Strengths { get; set; } = new();

        [JsonPropertyName("improvements")]
        public List<CvAiImprovement> Improvements { get; set; } = new();

        // Các vị trí phù hợp với hồ sơ.
        [JsonPropertyName("suggestedRoles")]
        public List<string> SuggestedRoles { get; set; } = new();
    }

    public class CvAiSkill
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        // Độ tin cậy 0-1.
        [JsonPropertyName("confidence")]
        public double Confidence { get; set; }

        // Đoạn trích nguyên văn từ CV làm bằng chứng.
        [JsonPropertyName("evidence")]
        public string Evidence { get; set; } = string.Empty;
    }

    public class CvAiImprovement
    {
        [JsonPropertyName("issue")]
        public string Issue { get; set; } = string.Empty;

        [JsonPropertyName("suggestion")]
        public string Suggestion { get; set; } = string.Empty;
    }

    /// <summary>
    /// Lỗi khi gọi AI, với thông báo tiếng Việt đã sẵn sàng hiển thị cho người dùng.
    /// </summary>
    public class CvAiAnalysisException(string message, Exception? inner = null) : Exception(message, inner);
}
