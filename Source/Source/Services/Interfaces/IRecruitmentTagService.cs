using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Tag tuyển dụng: danh mục, kiểm tra lựa chọn tag và luật ứng tuyển theo tag.
    /// Luật: CV chỉ nộp được vào tin có ít nhất một tag trùng với CV; tin chưa gắn tag thì nhận mọi CV.
    /// </summary>
    public interface IRecruitmentTagService
    {
        // Số tag tối đa cho một CV hoặc một tin.
        const int MaxTagsPerItem = 5;

        // Các tag đang dùng (bộ lọc, ô chọn tag).
        Task<List<RecruitmentTag>> GetActiveAsync();

        Task SaveForAdminAsync(Guid? id, string? code, string nameVi, string nameEn, short sortOrder);

        Task SetActiveAsync(Guid id, bool isActive);

        // Tag của một CV / một tin / nhiều CV.
        Task<List<RecruitmentTag>> GetByCVAsync(Guid cvId);
        Task<List<RecruitmentTag>> GetByJobPostingAsync(Guid jobPostingId);
        Task<Dictionary<Guid, List<RecruitmentTag>>> GetByCVsAsync(IReadOnlyCollection<Guid> cvIds);

        // Kiểm tra danh sách tag người dùng chọn: bỏ trùng, tối đa MaxTagsPerItem, tag phải tồn tại và đang dùng.
        // Trả về danh sách Id hợp lệ; ném ArgumentException nếu không hợp lệ.
        Task<List<Guid>> ValidateSelectionAsync(IEnumerable<Guid>? tagIds);

        // CV có được nộp vào tin này không (theo luật tag).
        Task<bool> CanApplyAsync(Guid cvId, Guid jobPostingId);
    }
}
