using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ tin tuyển dụng: soạn tin (nội dung vi / en, kỹ năng), gửi kiểm duyệt,
    /// quản trị viên duyệt / từ chối, đóng tin, tìm kiếm tin đang đăng.
    /// Vòng đời: Nháp -> Chờ duyệt -> Đang đăng (hoặc Bị từ chối -> sửa -> gửi lại) -> Đã đóng / Hết hạn.
    /// </summary>
    public interface IJobPostingService
    {
        // Lấy tin kèm công ty, nội dung, kỹ năng. Trả về null nếu không có hoặc đã xóa.
        Task<JobPosting?> GetDetailAsync(Guid id);

        // Tìm tin đang đăng theo bộ lọc, có phân trang (page bắt đầu từ 1). Tham số null = không lọc.
        Task<List<JobPosting>> SearchAsync(
            string? keyword, Guid? industryId, int? provinceCode, byte? jobType, byte? workMode, int page, int pageSize,
            IReadOnlyCollection<Guid>? tagIds = null);   // tagIds: tin có ít nhất một tag trong danh sách

        // Tìm tin đang đăng theo bộ lọc, trả về danh sách trang hiện tại kèm tổng số kết quả.
        Task<(List<JobPosting> Items, int TotalCount)> SearchPagedAsync(
            string? keyword, Guid? industryId,int? provinceCode,  byte? jobType,byte? workMode,
            string? sortBy,int page,int pageSize,IReadOnlyCollection<Guid>? tagIds = null,
            // Lọc "phù hợp với CV" (khác null là bật); sortBy = "match" để sắp theo độ phù hợp.
            CvMatchCriteria? cvMatch = null);


        // Lấy tất cả tin của một công ty (trang quản lý của nhà tuyển dụng).
        Task<List<JobPosting>> GetByCompanyAsync(Guid companyId);

        // Tìm tin cho trang quản trị (null = mọi trạng thái trừ nháp).
        Task<PagedResult<JobPosting>> SearchForAdminAsync(byte? status, string? keyword, int page, int pageSize);

        // Đếm số tin theo từng trạng thái (để hiện trên các tab lọc của Admin).
        Task<Dictionary<byte, int>> CountByStatusAsync();

        // Lấy hàng đợi tin chờ kiểm duyệt (cho quản trị viên).
        Task<List<Guid>> GetPendingReviewIdsAsync();

        // Lấy lịch sử kiểm duyệt của một tin.
        Task<List<JobPostingReview>> GetReviewHistoryAsync(Guid jobPostingId);

        // Nhà tuyển dụng tạo tin nháp kèm nội dung tiếng Việt (bắt buộc).
        Task<JobPosting> CreateDraftAsync(JobPosting postingData, JobPostingTranslation vietnameseContent, Guid employerProfileId);

        // Sửa thông tin chung của tin (chỉ khi tin đang là nháp hoặc bị từ chối).
        Task UpdateAsync(Guid jobPostingId, JobPosting postingData, Guid employerProfileId);

        // Thêm hoặc sửa nội dung tin theo một ngôn ngữ ("vi" hoặc "en").
        Task SaveTranslationAsync(Guid jobPostingId, JobPostingTranslation content, Guid employerProfileId);

        // Thêm hoặc sửa một kỹ năng yêu cầu của tin.
        Task SetSkillAsync(Guid jobPostingId, Guid skillId, bool isRequired, byte? minProficiencyLevel, Guid employerProfileId);

        // Bỏ một kỹ năng khỏi tin.
        Task RemoveSkillAsync(Guid jobPostingId, Guid skillId, Guid employerProfileId);

        // Gắn tag tuyển dụng cho tin (thay toàn bộ tag cũ, tối đa 5).
        Task SetTagsAsync(Guid jobPostingId, IEnumerable<Guid>? tagIds, Guid employerProfileId);

        // Gửi tin cho quản trị viên kiểm duyệt.
        Task SubmitForReviewAsync(Guid jobPostingId, Guid employerProfileId);

        // Quản trị viên duyệt tin -> tin được đăng công khai.
        Task ApproveAsync(Guid jobPostingId, Guid adminUserId);

        // Quản trị viên từ chối tin (bắt buộc có lý do).
        Task RejectAsync(Guid jobPostingId, Guid adminUserId, string reason);

        // Nhà tuyển dụng tự đóng tin đang đăng.
        Task CloseAsync(Guid jobPostingId, Guid employerProfileId);

        // Đóng tự động các tin đã quá hạn nộp (chạy định kỳ). Trả về số tin đã đóng.
        Task<int> CloseExpiredAsync();

        // Tăng lượt xem khi có người mở trang chi tiết tin.
        Task IncreaseViewCountAsync(Guid jobPostingId);

        // Xóa mềm tin.
        Task DeleteAsync(Guid jobPostingId, Guid employerProfileId);
    }
}
