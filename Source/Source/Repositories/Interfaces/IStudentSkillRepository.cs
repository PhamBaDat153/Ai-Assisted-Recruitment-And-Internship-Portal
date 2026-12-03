using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng StudentSkills (kỹ năng sinh viên tự khai). Khóa chính: StudentProfileId + SkillId.
    /// </summary>
    public interface IStudentSkillRepository : IRepository<StudentSkill>
    {
        // Lấy một kỹ năng của sinh viên. Trả về null nếu sinh viên chưa khai kỹ năng này.
        Task<StudentSkill?> GetAsync(Guid studentProfileId, Guid skillId);

        // Lấy tất cả kỹ năng của một sinh viên, kèm thông tin kỹ năng.
        Task<List<StudentSkill>> GetByStudentAsync(Guid studentProfileId);
    }
}
