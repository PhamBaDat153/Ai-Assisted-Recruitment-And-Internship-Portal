using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ kết quả AI so khớp CV với tin tuyển dụng.
    /// Mỗi lần chấm lại giữ lịch sử; chỉ kết quả mới nhất (IsLatest = true) được dùng để hiển thị.
    /// Kết quả chỉ mang tính tham khảo cho nhà tuyển dụng.
    /// </summary>
    public interface IMatchingResultService
    {
        // Lấy kết quả mới nhất của một cặp CV - tin. Trả về null nếu chưa chấm.
        Task<MatchingResult?> GetLatestAsync(Guid cvId, Guid jobPostingId);

        // Kết quả mới nhất của các CV đã nộp vào một tin, khóa là CVId (dùng để xếp hạng ứng viên).
        Task<Dictionary<Guid, MatchingResult>> GetLatestForCVsAsync(Guid jobPostingId, IReadOnlyCollection<Guid> cvIds);

        // Lấy các ứng viên phù hợp nhất với một tin (điểm cao nhất trước).
        Task<List<MatchingResult>> GetTopCandidatesAsync(Guid jobPostingId, int take);

        // Lấy các tin phù hợp nhất với một CV (điểm cao nhất trước).
        Task<List<MatchingResult>> GetTopJobsForCVAsync(Guid cvId, int take);

        // Lấy một kết quả kèm giải thích theo từng kỹ năng.
        Task<MatchingResult?> GetDetailAsync(Guid matchingResultId);

        // Lưu kết quả chấm mới (kèm giải thích theo kỹ năng). Kết quả cũ của cùng cặp CV - tin không còn là mới nhất.
        Task<MatchingResult> SaveResultAsync(MatchingResult resultData, List<MatchingResultSkill> skillDetails);
    }
}
