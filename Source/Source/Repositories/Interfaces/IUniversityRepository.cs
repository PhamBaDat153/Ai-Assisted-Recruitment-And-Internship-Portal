using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Universities (trường đại học / cao đẳng).
    /// </summary>
    public interface IUniversityRepository : IRepository<University>
    {
        // Tìm theo mã (Code). Trả về null nếu không có.
        Task<University?> GetByCodeAsync(string code);

        // Lấy danh sách đang hoạt động, sắp xếp theo tên tiếng Việt.
        Task<List<University>> GetActiveAsync();

        // Tìm theo từ khóa trong tên tiếng Việt hoặc tiếng Anh (chỉ lấy bản ghi đang hoạt động).
        Task<List<University>> SearchAsync(string keyword, int take);
    }
}
