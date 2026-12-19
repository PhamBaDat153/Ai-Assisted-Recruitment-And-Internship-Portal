using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Skills (danh mục kỹ năng dùng chung).
    /// </summary>
    public interface ISkillRepository : IRepository<Skill>
    {
        // Tìm kỹ năng theo tên đã chuẩn hóa (viết hoa, bỏ khoảng trắng thừa). Cột này là UNIQUE.
        Task<Skill?> GetByNormalizedNameAsync(string normalizedName);

        // Tìm kỹ năng đang hoạt động và đã được duyệt theo từ khóa.
        Task<List<Skill>> SearchAsync(string normalizedKeyword, int take);

        // Lấy toàn bộ kỹ năng đang hoạt động (từ điển để dò kỹ năng trong CV).
        Task<List<Skill>> GetActiveAsync();

        // Lấy các kỹ năng người dùng tự thêm, đang chờ quản trị viên duyệt.
        Task<List<Skill>> GetPendingApprovalAsync();
    }
}
