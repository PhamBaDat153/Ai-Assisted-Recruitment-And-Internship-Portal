using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ lưu gợi ý của AI giúp sinh viên cải thiện CV hoặc thư giới thiệu, và đánh giá của sinh viên.
    /// Việc gọi mô hình AI để sinh gợi ý nằm ở service AI riêng; service này chỉ lưu và đọc kết quả.
    /// </summary>
    public interface IAISuggestionService
    {
        // Lấy các gợi ý gần đây của sinh viên.
        Task<List<AISuggestion>> GetByStudentAsync(Guid studentProfileId, int take);

        // Lấy góp ý mới nhất của AI cho một CV (null nếu chưa phân tích).
        Task<AISuggestion?> GetLatestForCVAsync(Guid cvId);

        // Lấy nhận xét mới nhất của AI khi so sánh một CV với một tin (null nếu chưa so sánh).
        Task<AISuggestion?> GetLatestForCVAndJobAsync(Guid cvId, Guid jobPostingId);

        // Lưu một gợi ý mới.
        Task<AISuggestion> CreateAsync(AISuggestion suggestionData);

        // Sinh viên chấm điểm gợi ý (1-5 sao).
        Task RateAsync(Guid suggestionId, Guid studentProfileId, byte rating);
    }
}
