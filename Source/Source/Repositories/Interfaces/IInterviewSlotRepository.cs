using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng InterviewSlots (khung giờ phỏng vấn nhà tuyển dụng đề xuất).
    /// </summary>
    public interface IInterviewSlotRepository : IRepository<InterviewSlot>
    {
        // Lấy các khung giờ của một vòng phỏng vấn, sớm nhất trước.
        Task<List<InterviewSlot>> GetByInterviewAsync(Guid interviewId);
    }
}
