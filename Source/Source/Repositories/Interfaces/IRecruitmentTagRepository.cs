using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho danh mục tag tuyển dụng và 2 bảng nối JobPostingTags, CVTags.
    /// </summary>
    public interface IRecruitmentTagRepository : IRepository<RecruitmentTag>
    {
        // Các tag đang dùng, theo thứ tự hiển thị.
        Task<List<RecruitmentTag>> GetActiveAsync();

        // Các tag theo danh sách Id (bỏ qua Id không tồn tại).
        Task<List<RecruitmentTag>> GetByIdsAsync(IReadOnlyCollection<Guid> ids);

        // Tag của một CV / một tin.
        Task<List<RecruitmentTag>> GetByCVAsync(Guid cvId);
        Task<List<RecruitmentTag>> GetByJobPostingAsync(Guid jobPostingId);

        // Tag của nhiều CV một lần (trang danh sách CV), khóa là CVId.
        Task<Dictionary<Guid, List<RecruitmentTag>>> GetByCVsAsync(IReadOnlyCollection<Guid> cvIds);

        // Thay toàn bộ tag của CV / tin bằng danh sách mới. Chỉ đánh dấu thay đổi, gọi SaveChangesAsync để lưu.
        Task ReplaceCVTagsAsync(Guid cvId, IReadOnlyCollection<Guid> tagIds);
        Task ReplaceJobPostingTagsAsync(Guid jobPostingId, IReadOnlyCollection<Guid> tagIds);

        // Luật ứng tuyển: tin không có tag, hoặc CV có ít nhất một tag trùng với tin.
        Task<bool> CVMatchesJobPostingAsync(Guid cvId, Guid jobPostingId);
    }
}
