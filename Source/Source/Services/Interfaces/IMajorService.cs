using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ danh mục ngành học (Major).
    /// </summary>
    public interface IMajorService
    {
        // Lấy danh sách ngành học đang hoạt động (dùng cho dropdown).
        Task<List<Major>> GetActiveAsync();

        // Tìm ngành học theo từ khóa (ô gợi ý khi gõ), tối đa 20 kết quả.
        Task<List<Major>> SearchAsync(string keyword);

        // Lấy một ngành học theo Id. Trả về null nếu không có.
        Task<Major?> GetByIdAsync(Guid id);

        // Thêm ngành học mới. Báo lỗi nếu mã đã tồn tại.
        Task<Major> CreateAsync(string? code, string nameVi, string? nameEn);

        // Cập nhật thông tin ngành học.
        Task UpdateAsync(Guid id, string nameVi, string? nameEn);

        // Bật / tắt trạng thái hoạt động (thay cho xóa hẳn, vì sinh viên có thể đang tham chiếu).
        Task SetActiveAsync(Guid id, bool isActive);
    }
}
