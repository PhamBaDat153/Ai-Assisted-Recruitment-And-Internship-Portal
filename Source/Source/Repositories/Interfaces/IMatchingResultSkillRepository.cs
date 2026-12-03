using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng MatchingResultSkills (giải thích điểm theo kỹ năng: khớp, thiếu, dư).
    /// Khóa chính: MatchingResultId + SkillId.
    /// </summary>
    public interface IMatchingResultSkillRepository : IRepository<MatchingResultSkill>
    {
        // Lấy giải thích theo kỹ năng của một kết quả so khớp.
        Task<List<MatchingResultSkill>> GetByMatchingResultAsync(Guid matchingResultId);
    }
}
