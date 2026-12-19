using Source.Models.AI;
using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ phân tích CV bằng AI: kiểm tra quyền, gọi ICvAiAnalyzer rồi lưu kết quả
    /// (kỹ năng khớp danh mục -> CVParsedSkills, toàn bộ nhận xét -> AISuggestions).
    /// </summary>
    public interface ICvAiAnalysisService
    {
        // Phân tích CV của sinh viên bằng AI và lưu kết quả. Trả về kết quả kèm số kỹ năng khớp danh mục.
        // Ném InvalidOperationException nếu sinh viên chưa cho phép AI xử lý hoặc CV không có chữ,
        // KeyNotFoundException nếu không tìm thấy CV, CvAiAnalysisException nếu gọi AI thất bại.
        Task<(CvAiAnalysis Analysis, int MatchedSkillCount)> AnalyzeAsync(StudentProfile profile, Guid cvId, CancellationToken cancellationToken = default);

        // Lấy kết quả phân tích AI mới nhất của một CV (null nếu chưa có).
        Task<(AISuggestion Record, CvAiAnalysis Analysis)?> GetLatestAsync(Guid cvId);
    }
}
