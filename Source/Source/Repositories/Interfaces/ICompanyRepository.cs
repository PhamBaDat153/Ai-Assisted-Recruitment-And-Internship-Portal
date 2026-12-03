using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Companies.
    /// Công ty dùng xóa mềm (DeletedAt): các hàm ở đây tự bỏ qua công ty đã bị xóa.
    /// </summary>
    public interface ICompanyRepository : IRepository<Company>
    {
        // Lấy công ty kèm ngành, tỉnh, phường (dùng cho trang chi tiết).
        Task<Company?> GetDetailAsync(Guid id);

        // Tìm công ty theo mã số thuế (cột UNIQUE).
        Task<Company?> GetByTaxIdAsync(string taxIdentificationNumber);

        // Lấy các công ty do một tài khoản đăng ký.
        Task<List<Company>> GetByCreatorAsync(Guid createdByUserId);

        // Lấy các công ty theo trạng thái xác minh (ví dụ: hàng đợi chờ duyệt).
        Task<List<Company>> GetByVerificationStatusAsync(byte verificationStatus);
    }
}
