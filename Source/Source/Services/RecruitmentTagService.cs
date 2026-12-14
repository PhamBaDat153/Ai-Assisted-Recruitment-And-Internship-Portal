using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IRecruitmentTagService.
    /// </summary>
    public class RecruitmentTagService : IRecruitmentTagService
    {
        private readonly IRecruitmentTagRepository _tagRepository;

        public RecruitmentTagService(IRecruitmentTagRepository tagRepository)
        {
            _tagRepository = tagRepository;
        }

        public Task<List<RecruitmentTag>> GetActiveAsync() => _tagRepository.GetActiveAsync();

        public Task<List<RecruitmentTag>> GetByCVAsync(Guid cvId) => _tagRepository.GetByCVAsync(cvId);

        public Task<List<RecruitmentTag>> GetByJobPostingAsync(Guid jobPostingId) => _tagRepository.GetByJobPostingAsync(jobPostingId);

        public Task<Dictionary<Guid, List<RecruitmentTag>>> GetByCVsAsync(IReadOnlyCollection<Guid> cvIds) => _tagRepository.GetByCVsAsync(cvIds);

        public async Task<List<Guid>> ValidateSelectionAsync(IEnumerable<Guid>? tagIds)
        {
            // Bước 1: bỏ Id rỗng và Id trùng.
            List<Guid> ids = (tagIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
            if (ids.Count > IRecruitmentTagService.MaxTagsPerItem)
            {
                throw new ArgumentException($"Chỉ được chọn tối đa {IRecruitmentTagService.MaxTagsPerItem} tag.");
            }

            // Bước 2: mọi tag phải tồn tại và đang dùng.
            List<RecruitmentTag> tags = await _tagRepository.GetByIdsAsync(ids);
            if (tags.Count != ids.Count || tags.Any(tag => !tag.IsActive))
            {
                throw new ArgumentException("Có tag không hợp lệ hoặc đã ngừng sử dụng. Vui lòng chọn lại.");
            }

            return ids;
        }

        public Task<bool> CanApplyAsync(Guid cvId, Guid jobPostingId) => _tagRepository.CVMatchesJobPostingAsync(cvId, jobPostingId);
    }
}
