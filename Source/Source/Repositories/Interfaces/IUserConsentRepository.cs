using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng UserConsents (lịch sử đồng ý / rút đồng ý xử lý dữ liệu, chỉ thêm, không sửa).
    /// </summary>
    public interface IUserConsentRepository : IRepository<UserConsent>
    {
        // Lấy toàn bộ lịch sử đồng ý của người dùng, mới nhất trước.
        Task<List<UserConsent>> GetByUserAsync(Guid userId);

        // Lấy bản ghi mới nhất của người dùng cho một mục đích. Trả về null nếu chưa từng ghi nhận.
        Task<UserConsent?> GetLatestAsync(Guid userId, byte purpose);
    }
}
