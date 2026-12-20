using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ phỏng vấn: nhà tuyển dụng tạo vòng phỏng vấn kèm các khung giờ đề xuất,
    /// sinh viên chọn một khung giờ, nhà tuyển dụng ghi kết quả.
    /// Vòng đời: Đã đề xuất giờ -> Đã lên lịch -> Hoàn thành / Vắng mặt (hoặc Hủy).
    /// </summary>
    public interface IInterviewService
    {
        // Lấy các vòng phỏng vấn của một hồ sơ.
        Task<List<Interview>> GetByApplicationAsync(Guid applicationId);

        Task<List<Interview>> GetByCompanyAsync(Guid companyId);

        // Lấy một vòng phỏng vấn đầy đủ. Trả về null nếu không có.
        Task<Interview?> GetDetailAsync(Guid interviewId);

        // Nhà tuyển dụng tạo vòng phỏng vấn mới với ít nhất một khung giờ. Số vòng được tự tăng.
        Task<Interview> CreateAsync(Guid applicationId, Interview interviewData, List<InterviewSlot> slots, Guid employerProfileId, Guid employerUserId);

        // Sinh viên chọn một khung giờ.
        Task SelectSlotAsync(Guid interviewId, Guid slotId, Guid studentProfileId, string? version);

        Task RescheduleAsync(Guid interviewId, Interview interviewData, List<InterviewSlot> slots, string? version);

        // Hủy vòng phỏng vấn.
        Task CancelAsync(Guid interviewId, string? version);

        // Ghi kết quả phỏng vấn (Đạt / Không đạt / Chờ) và nhận xét.
        Task CompleteAsync(Guid interviewId, byte outcome, string? feedback);

        // Ghi nhận sinh viên vắng mặt.
        Task MarkNoShowAsync(Guid interviewId);
    }
}
