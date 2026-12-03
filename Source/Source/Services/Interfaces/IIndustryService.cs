using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Các nghiệp vụ liên quan đến ngành nghề (Industry).
    /// Controller chỉ gọi các hàm ở đây, không truy cập DB trực tiếp.
    /// </summary>
    public interface IIndustryService
    {
        // Lấy danh sách ngành đang hoạt động (dùng cho dropdown, trang danh sách).
        Task<List<Industry>> GetActiveAsync();

        // Lấy một ngành theo Id. Trả về null nếu không tìm thấy.
        Task<Industry?> GetByIdAsync(Guid id);

        // Tạo ngành mới. Báo lỗi nếu mã ngành đã tồn tại.
        Task<Industry> CreateAsync(string code, string nameVi, string nameEn);

        // Cập nhật tên tiếng Việt và tiếng Anh của một ngành.
        Task UpdateAsync(Guid id, string nameVi, string nameEn);

        // Bật hoặc tắt trạng thái hoạt động của một ngành (thay cho xóa hẳn).
        Task SetActiveAsync(Guid id, bool isActive);
    }
}
