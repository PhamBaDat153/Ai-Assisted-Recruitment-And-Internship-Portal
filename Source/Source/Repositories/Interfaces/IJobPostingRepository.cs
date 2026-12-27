using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng JobPostings (tin tuyển dụng). Có xóa mềm (DeletedAt).
    /// </summary>
    public interface IJobPostingRepository : IRepository<JobPosting>
    {
        // Lấy tin kèm công ty, ngành, địa điểm, nội dung các ngôn ngữ và kỹ năng yêu cầu.
        Task<JobPosting?> GetDetailAsync(Guid id);

        // Lấy tất cả tin của một công ty (mọi trạng thái), mới nhất trước.
        Task<List<JobPosting>> GetByCompanyAsync(Guid companyId);

        // Tìm tin cho trang quản trị theo trạng thái (null = mọi trạng thái trừ nháp) và từ khóa (tiêu đề / tên công ty).
        Task<PagedResult<JobPosting>> SearchForAdminAsync(byte? status, string? keyword, int page, int pageSize);

        // Đếm số tin theo từng trạng thái.
        Task<Dictionary<byte, int>> CountByStatusAsync();

        // Lấy ID các tin đang chờ duyệt theo thứ tự của danh sách quản trị.
        Task<List<Guid>> GetPendingReviewIdsAsync();

        // Tìm tin đang đăng và còn hạn nộp, có thể lọc theo từ khóa, ngành, tỉnh, loại việc, hình thức làm việc.
        // Tham số null nghĩa là không lọc theo tiêu chí đó.
        Task<List<JobPosting>> SearchPublishedAsync(
            string? keyword, Guid? industryId, int? provinceCode, byte? jobType, byte? workMode,
            DateOnly today, int skip, int take, IReadOnlyCollection<Guid>? tagIds = null);   // tagIds: có ít nhất một tag


        // Tìm tin công khai có đếm tổng số kết quả, tìm theo tiêu đề / kỹ năng / tên công ty và hỗ trợ sắp xếp.
        Task<(List<JobPosting> Items, int TotalCount)> SearchPublishedPagedAsync( string? keyword,
            Guid? industryId, int? provinceCode, byte? jobType, byte? workMode,
            string? sortBy,  DateOnly today,  int page,  int pageSize,
            IReadOnlyCollection<Guid>? tagIds = null,
            // Lọc "phù hợp với CV" (khác null là bật): trùng ít nhất 1 kỹ năng hoặc 1 tag, cộng các điều kiện
            // khu vực / kinh nghiệm có trong cvMatch. sortBy = "match" sắp theo số kỹ năng khớp.
            CvMatchCriteria? cvMatch = null);



        // Lấy các tin đang đăng của một công ty (để đóng hàng loạt khi công ty bị đình chỉ).
        Task<List<JobPosting>> GetPublishedByCompanyAsync(Guid companyId);

        // Lấy các tin đang đăng nhưng đã quá hạn nộp (để đóng tự động).
        Task<List<JobPosting>> GetPublishedPastDeadlineAsync(DateOnly today);
    }
}
