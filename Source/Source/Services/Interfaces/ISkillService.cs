using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ danh mục kỹ năng (Skill), dùng chung cho sinh viên, CV, tin tuyển dụng và AI so khớp.
    /// </summary>
    public interface ISkillService
    {
        // Tìm kỹ năng đã duyệt theo từ khóa (ô gợi ý khi gõ), tối đa 20 kết quả.
        Task<List<Skill>> SearchAsync(string keyword);

        // Lấy kỹ năng theo Id. Trả về null nếu không có.
        Task<Skill?> GetByIdAsync(Guid id);

        // Trả về kỹ năng có tên này; nếu chưa có thì tạo mới ở trạng thái chờ duyệt.
        // Dùng khi người dùng gõ kỹ năng mới, hoặc khi AI trích xuất kỹ năng từ CV.
        Task<Skill> GetOrCreateAsync(string name, byte category);

        // Lấy các kỹ năng chờ quản trị viên duyệt.
        Task<List<Skill>> GetPendingApprovalAsync();

        // Quản trị viên duyệt kỹ năng (cho phép hiện trong ô tìm kiếm).
        Task ApproveAsync(Guid id);

        Task SaveForAdminAsync(Guid? id, string name, byte category);

        // Bật / tắt trạng thái hoạt động của kỹ năng.
        Task SetActiveAsync(Guid id, bool isActive);
    }
}
