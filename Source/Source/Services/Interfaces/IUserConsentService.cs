using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ đồng ý xử lý dữ liệu cá nhân (Nghị định 13/2023/NĐ-CP).
    /// Bảng chỉ thêm, không sửa: mỗi lần đồng ý hoặc rút đồng ý là một dòng mới,
    /// trạng thái hiện tại = dòng mới nhất của từng mục đích.
    /// </summary>
    public interface IUserConsentService
    {
        // Lấy toàn bộ lịch sử đồng ý của người dùng.
        Task<List<UserConsent>> GetHistoryAsync(Guid userId);

        // Kiểm tra người dùng hiện có đang đồng ý cho một mục đích không (ví dụ: cho AI xử lý CV).
        Task<bool> HasConsentAsync(Guid userId, byte purpose);

        // Ghi nhận người dùng đồng ý một mục đích theo phiên bản chính sách hiện tại.
        Task GrantAsync(Guid userId, byte purpose, string policyVersion, string? ipAddress);

        // Ghi nhận người dùng rút lại đồng ý.
        Task WithdrawAsync(Guid userId, byte purpose, string? ipAddress);
    }
}
