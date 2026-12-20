using Source.Models.AI;
using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ AI so sánh CV với tin tuyển dụng: kiểm tra quyền, gọi ICvJobMatcher,
    /// lưu điểm vào MatchingResults (+ MatchingResultSkills) và nhận xét đầy đủ vào AISuggestions.
    /// </summary>
    public interface ICvJobMatchService
    {
        // Kết quả so sánh mới nhất giữa một CV và một tin (null nếu chưa so sánh).
        Task<CvJobMatchSnapshot?> GetLatestAsync(Guid cvId, Guid jobPostingId);

        // So sánh CV của sinh viên với tin bằng AI rồi lưu kết quả.
        // Ném InvalidOperationException (chưa cho phép AI / CV không có chữ / tin không xem được),
        // KeyNotFoundException (không tìm thấy CV hoặc tin), CvAiAnalysisException (gọi AI thất bại).
        Task<CvJobMatchSnapshot> AnalyzeAsync(StudentProfile profile, Guid cvId, Guid jobPostingId, CancellationToken cancellationToken = default);

        // Trạng thái từng CV so với mức phù hợp AI tối thiểu của tin (theo kết quả AI mới nhất), khóa là CVId.
        Task<Dictionary<Guid, CvApplyGate>> GetApplyGatesAsync(JobPosting posting, IEnumerable<CV> cvs);
    }

    /// <summary>
    /// Một lần so sánh đã lưu: điểm trong MatchingResults và nhận xét đọc từ AISuggestions.
    /// </summary>
    public record CvJobMatchSnapshot(MatchingResult Result, CvJobMatchResult Detail);
}
