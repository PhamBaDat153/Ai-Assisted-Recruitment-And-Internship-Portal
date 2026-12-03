using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng CVParsedSkills (kỹ năng AI trích xuất từ CV). Khóa chính: CVId + SkillId.
    /// </summary>
    public interface ICVParsedSkillRepository : IRepository<CVParsedSkill>
    {
        // Lấy các kỹ năng trích xuất từ một CV, độ tin cậy cao nhất trước.
        Task<List<CVParsedSkill>> GetByCVAsync(Guid cvId);
    }
}
