using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng MatchingResults (điểm phù hợp AI giữa CV và tin tuyển dụng).
    /// IsLatest = true đánh dấu kết quả mới nhất của mỗi cặp CV - tin.
    /// </summary>
    public interface IMatchingResultRepository : IRepository<MatchingResult>
    {
        // Lấy kết quả mới nhất của một cặp CV - tin. Trả về null nếu chưa chấm.
        Task<MatchingResult?> GetLatestAsync(Guid cvId, Guid jobPostingId);

        // Lấy kết quả mới nhất của các CV cho một tin, điểm cao nhất trước (gợi ý ứng viên).
        Task<List<MatchingResult>> GetLatestByJobPostingAsync(Guid jobPostingId, int take);

        // Kết quả mới nhất của các CV đã chọn với một tin (CV ứng tuyển vào tin), khóa là CVId.
        Task<Dictionary<Guid, MatchingResult>> GetLatestForCVsAsync(Guid jobPostingId, IReadOnlyCollection<Guid> cvIds);

        // Lấy kết quả mới nhất của một CV với các tin, điểm cao nhất trước (gợi ý việc làm).
        Task<List<MatchingResult>> GetLatestByCVAsync(Guid cvId, int take);

        // Lấy một kết quả kèm giải thích theo từng kỹ năng.
        Task<MatchingResult?> GetDetailAsync(Guid id);
    }
}
