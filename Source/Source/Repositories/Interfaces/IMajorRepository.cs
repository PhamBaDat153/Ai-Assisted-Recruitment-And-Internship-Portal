using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Majors (ngành học).
    /// </summary>
    public interface IMajorRepository : IRepository<Major>
    {
        // Tìm theo mã (Code). Trả về null nếu không có.
        Task<Major?> GetByCodeAsync(string code);

        // Lấy danh sách đang hoạt động, sắp xếp theo tên tiếng Việt.
        Task<List<Major>> GetActiveAsync();

        // Tìm theo từ khóa trong tên tiếng Việt hoặc tiếng Anh (chỉ lấy bản ghi đang hoạt động).
        Task<List<Major>> SearchAsync(string keyword, int take);
    }
}
