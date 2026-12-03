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

        // Lưu một gợi ý mới.
        Task<AISuggestion> CreateAsync(AISuggestion suggestionData);

        // Sinh viên chấm điểm gợi ý (1-5 sao).
        Task RateAsync(Guid suggestionId, Guid studentProfileId, byte rating);
    }
}
