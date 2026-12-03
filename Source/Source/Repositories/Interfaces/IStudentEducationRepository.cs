using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng StudentEducations (quá trình học tập của sinh viên).
    /// </summary>
    public interface IStudentEducationRepository : IRepository<StudentEducation>
    {
        // Lấy quá trình học tập của một sinh viên, mới nhất trước, kèm tên trường và ngành.
        Task<List<StudentEducation>> GetByStudentAsync(Guid studentProfileId);
    }
}
