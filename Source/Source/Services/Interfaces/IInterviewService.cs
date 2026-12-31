using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ phỏng vấn: nhà tuyển dụng tạo vòng phỏng vấn kèm các khung giờ đề xuất,
    /// sinh viên chọn một khung giờ, nhà tuyển dụng ghi kết quả. Chỉ thao tác được khi hồ sơ đang ở bước Phỏng vấn.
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
        Task<Interview> CreateAsync(Guid applicationId, Interview interviewData, List<InterviewSlot> slots, Guid employerProfileId);

        // Sinh viên chọn một khung giờ.
        Task SelectSlotAsync(Guid interviewId, Guid slotId, Guid studentProfileId, string? version);

        Task RescheduleAsync(Guid interviewId, Interview interviewData, List<InterviewSlot> slots, string? version);

        // Hủy vòng phỏng vấn.
        Task CancelAsync(Guid interviewId, string? version);

        // Ghi kết quả Đạt / Không đạt và nhận xét nội bộ, chỉ sau giờ bắt đầu.
        // Không đạt thì hồ sơ dừng luôn, nên bắt buộc có lý do gửi ứng viên.
        Task RecordResultAsync(Guid interviewId, byte outcome, string? feedback, string? reason, Guid employerUserId, string? version);

        // Ghi nhận sinh viên vắng mặt, chỉ sau giờ bắt đầu. Hồ sơ vẫn ở bước Phỏng vấn để mời lại.
        Task MarkNoShowAsync(Guid interviewId, string? feedback, string? version);
    }
}
