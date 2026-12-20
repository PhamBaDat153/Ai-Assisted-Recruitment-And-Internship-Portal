using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ hồ sơ ứng tuyển: sinh viên nộp hồ sơ / rút hồ sơ,
    /// nhà tuyển dụng chuyển hồ sơ qua các bước của phễu tuyển dụng, lưu lịch sử mỗi lần đổi trạng thái.
    /// </summary>
    public interface IApplicationService
    {
        // Lấy danh sách trạng thái theo thứ tự phễu (dùng cho bộ lọc, dropdown).
        Task<List<ApplicationStatus>> GetStatusesAsync();

        // Lấy các hồ sơ sinh viên đã nộp.
        Task<List<Application>> GetByStudentAsync(Guid studentProfileId);

        Task<Application?> GetForPostingAsync(Guid studentProfileId, Guid jobPostingId);

        // Lấy các hồ sơ nộp vào một tin. statusId = null nghĩa là mọi trạng thái.
        Task<List<Application>> GetByJobPostingAsync(Guid jobPostingId, byte? statusId);

        // Lấy hồ sơ đầy đủ. Trả về null nếu không có.
        Task<Application?> GetDetailAsync(Guid applicationId);

        // Lấy lịch sử đổi trạng thái của hồ sơ.
        Task<List<ApplicationStatusHistory>> GetHistoryAsync(Guid applicationId);

        // Sinh viên nộp hồ sơ vào một tin, kèm một CV và thư giới thiệu (không bắt buộc).
        // studentUserId là tài khoản của sinh viên, dùng để ghi "ai đổi trạng thái" trong lịch sử.
        Task<Application> ApplyAsync(Guid studentProfileId, Guid studentUserId, Guid jobPostingId, Guid cvId, string? coverLetter);

        // Nhà tuyển dụng đổi trạng thái hồ sơ (ví dụ: Đang xem xét -> Phỏng vấn).
        Task ChangeStatusAsync(Guid applicationId, byte newStatusId, Guid changedByUserId, string? note);

        // Sinh viên rút hồ sơ.
        Task WithdrawAsync(Guid applicationId, Guid studentProfileId, Guid studentUserId);
    }
}
