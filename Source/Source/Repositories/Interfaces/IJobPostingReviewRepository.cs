using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng JobPostingReviews (lịch sử kiểm duyệt tin, chỉ thêm, không sửa).
    /// </summary>
    public interface IJobPostingReviewRepository : IRepository<JobPostingReview>
    {
        // Lấy lịch sử kiểm duyệt của một tin, mới nhất trước.
        Task<List<JobPostingReview>> GetByJobPostingAsync(Guid jobPostingId);
    }
}
