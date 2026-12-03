using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng StudentExperiences (kinh nghiệm: việc làm, thực tập, dự án, hoạt động).
    /// </summary>
    public interface IStudentExperienceRepository : IRepository<StudentExperience>
    {
        // Lấy kinh nghiệm của một sinh viên, mới nhất trước.
        Task<List<StudentExperience>> GetByStudentAsync(Guid studentProfileId);
    }
}
