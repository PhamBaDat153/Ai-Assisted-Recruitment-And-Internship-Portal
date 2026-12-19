using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng AISuggestions (gợi ý AI cải thiện CV / thư giới thiệu).
    /// </summary>
    public interface IAISuggestionRepository : IRepository<AISuggestion>
    {
        // Lấy các gợi ý của một sinh viên, mới nhất trước.
        Task<List<AISuggestion>> GetByStudentAsync(Guid studentProfileId, int take);

        // Lấy góp ý mới nhất của AI cho riêng một CV (không gắn tin nào) theo loại đối tượng (null nếu chưa có).
        Task<AISuggestion?> GetLatestByCVAsync(Guid cvId, byte targetType);

        // Lấy nhận xét mới nhất của AI khi so sánh một CV với một tin (null nếu chưa có).
        Task<AISuggestion?> GetLatestByCVAndJobAsync(Guid cvId, Guid jobPostingId);
    }
}
