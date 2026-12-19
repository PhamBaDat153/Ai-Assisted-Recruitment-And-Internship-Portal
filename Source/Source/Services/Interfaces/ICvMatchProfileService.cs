using Source.Models.Entities;
using Source.Models.Search;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Suy ra kỹ năng, tag, khu vực và cấp kinh nghiệm từ CV mặc định + hồ sơ sinh viên,
    /// dùng cho bộ lọc việc làm "Phù hợp với CV".
    /// </summary>
    public interface ICvMatchProfileService
    {
        // Trả về null nếu sinh viên chưa có CV mặc định.
        Task<CvMatchProfile?> BuildAsync(StudentProfile profile);
    }
}
