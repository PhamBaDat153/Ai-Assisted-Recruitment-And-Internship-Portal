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
    }
}
