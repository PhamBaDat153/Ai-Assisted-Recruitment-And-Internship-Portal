using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ danh mục trường (University).
    /// </summary>
    public interface IUniversityService
    {
        // Lấy danh sách trường đang hoạt động (dùng cho dropdown).
        Task<List<University>> GetActiveAsync();

        // Tìm trường theo từ khóa (ô gợi ý khi gõ), tối đa 20 kết quả.
        Task<List<University>> SearchAsync(string keyword);

        // Lấy một trường theo Id. Trả về null nếu không có.
        Task<University?> GetByIdAsync(Guid id);

        // Thêm trường mới. Báo lỗi nếu mã đã tồn tại.
        Task<University> CreateAsync(string code, string nameVi, string? nameEn, int? provinceCode);

        // Cập nhật thông tin trường.
        Task UpdateAsync(Guid id, string nameVi, string? nameEn, int? provinceCode);

        // Bật / tắt trạng thái hoạt động (thay cho xóa hẳn, vì sinh viên có thể đang tham chiếu).
        Task SetActiveAsync(Guid id, bool isActive);
    }
}
