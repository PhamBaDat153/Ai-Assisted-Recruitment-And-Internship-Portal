using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng JobPostingSkills (kỹ năng yêu cầu của tin). Khóa chính: JobPostingId + SkillId.
    /// </summary>
    public interface IJobPostingSkillRepository : IRepository<JobPostingSkill>
    {
        // Lấy một dòng kỹ năng của tin. Trả về null nếu tin chưa có kỹ năng này.
        Task<JobPostingSkill?> GetAsync(Guid jobPostingId, Guid skillId);

        // Lấy tất cả kỹ năng của một tin, kèm thông tin kỹ năng.
        Task<List<JobPostingSkill>> GetByJobPostingAsync(Guid jobPostingId);
    }
}
