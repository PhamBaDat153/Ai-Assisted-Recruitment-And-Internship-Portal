using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ hồ sơ ứng tuyển: sinh viên nộp hồ sơ / rút hồ sơ,
    /// hồ sơ đi lần lượt qua 5 bước tuyển dụng (luật ở RecruitmentFlow), lưu lịch sử mỗi lần đổi bước.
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

        // Nhà tuyển dụng hoàn thành bước đang mở và mở bước kế tiếp (nhận hồ sơ, kết luận Đạt, gửi đề nghị).
        // expectedStep là bước người dùng đang thấy: hồ sơ đã sang bước khác thì báo lỗi, không đi tiếp hai bước.
        Task AdvanceAsync(Guid applicationId, byte expectedStep, Guid employerUserId, string? note);

        // Nhà tuyển dụng dừng hồ sơ ở bước đang mở; bắt buộc có lý do gửi ứng viên.
        Task RejectAsync(Guid applicationId, byte expectedStep, Guid employerUserId, string? reason);

        // Sinh viên nhận lời đề nghị: cách duy nhất để hồ sơ sang "Đã tuyển".
        Task AcceptOfferAsync(Guid applicationId, Guid studentProfileId, Guid studentUserId);

        // Sinh viên rút hồ sơ ở bước đang mở (ở bước 4 là từ chối lời mời nhận việc).
        Task WithdrawAsync(Guid applicationId, byte expectedStep, Guid studentProfileId, Guid studentUserId, string? reason);
    }
}
