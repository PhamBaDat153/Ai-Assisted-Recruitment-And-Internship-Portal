using Source.Models.Entities;
using Microsoft.EntityFrameworkCore;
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

        // Các tag đang được sử dụng.
        public Task<List<RecruitmentTag>> GetActiveAsync() => _tagRepository.GetActiveAsync();

        // Thêm hoặc sửa tag. Mã chỉ đặt khi tạo mới, viết hoa và không được trùng.
        public async Task SaveForAdminAsync(Guid? id, string? code, string nameVi, string nameEn, short sortOrder)
        {
            RecruitmentTag tag;
            if (id.HasValue)
            {
                tag = await _tagRepository.GetByIdAsync(id.Value) ?? throw new KeyNotFoundException("Không tìm thấy tag.");
            }
            else
            {
                string normalized = (code ?? "").Trim().ToUpperInvariant();
                if (normalized.Length is < 1 or > 30 ||
                    normalized.Any(character => character is not (>= 'A' and <= 'Z' or >= '0' and <= '9' or '_')))
                    throw new ArgumentException("Mã tag chỉ dùng chữ A–Z, chữ số và dấu gạch dưới.");

                if (await _tagRepository.Query().AnyAsync(item => item.Code == normalized))
                    throw new InvalidOperationException("Mã tag đã tồn tại.");

                tag = new RecruitmentTag { Code = normalized, IsActive = true };
                await _tagRepository.AddAsync(tag);
            }

            tag.NameVi = nameVi.Trim();
            tag.NameEn = nameEn.Trim();
            tag.SortOrder = sortOrder;
            await _tagRepository.SaveChangesAsync();
        }

        // Bật / tắt một tag.
        public async Task SetActiveAsync(Guid id, bool isActive)
        {
            RecruitmentTag tag = await _tagRepository.GetByIdAsync(id) ?? throw new KeyNotFoundException("Không tìm thấy tag.");
            tag.IsActive = isActive;
            await _tagRepository.SaveChangesAsync();
        }

        // Tag của một CV.
        public Task<List<RecruitmentTag>> GetByCVAsync(Guid cvId) => _tagRepository.GetByCVAsync(cvId);

        // Tag của một tin.
        public Task<List<RecruitmentTag>> GetByJobPostingAsync(Guid jobPostingId) => _tagRepository.GetByJobPostingAsync(jobPostingId);

        // Tag của nhiều CV, lấy trong một truy vấn.
        public Task<Dictionary<Guid, List<RecruitmentTag>>> GetByCVsAsync(IReadOnlyCollection<Guid> cvIds) => _tagRepository.GetByCVsAsync(cvIds);

        // Kiểm tra các tag người dùng chọn và trả về danh sách đã làm sạch.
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

        // CV có tag phù hợp để nộp vào tin hay không.
        public Task<bool> CanApplyAsync(Guid cvId, Guid jobPostingId) => _tagRepository.CVMatchesJobPostingAsync(cvId, jobPostingId);
    }
}
