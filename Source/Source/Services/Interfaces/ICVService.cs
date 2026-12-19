using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ CV: lưu thông tin tệp CV sinh viên tải lên, chọn CV mặc định, xóa,
    /// và ghi nhận kết quả AI phân tích CV (kỹ năng trích xuất).
    ///
    /// Service này chỉ lưu THÔNG TIN tệp. Việc lưu tệp thật vào kho (thư mục / cloud) và tính mã băm SHA-256
    /// do controller hoặc một service lưu trữ riêng làm trước, rồi truyền kết quả vào đây.
    /// </summary>
    public interface ICVService
    {
        // Lấy các CV của sinh viên.
        Task<List<CV>> GetByStudentAsync(Guid studentProfileId);

        // Gắn tag tuyển dụng cho CV (thay toàn bộ tag cũ, tối đa 5 tag).
        Task SetTagsAsync(Guid studentProfileId, Guid cvId, IEnumerable<Guid>? tagIds);

        // Lọc CV mặc định của sinh viên đang tìm việc theo tag (có ít nhất một tag trong danh sách).
        Task<List<CV>> FilterByTagsAsync(IEnumerable<Guid> tagIds, int take);

        // Lấy CV mặc định của sinh viên. Trả về null nếu chưa có CV nào.
        Task<CV?> GetDefaultAsync(Guid studentProfileId);

        // Lấy một CV, chỉ khi nó thuộc về sinh viên. Trả về null nếu không có.
        Task<CV?> GetForStudentAsync(Guid studentProfileId, Guid cvId);

        // Ghi nhận một CV mới tải lên. CV đầu tiên tự động thành CV mặc định.
        Task<CV> UploadAsync(Guid studentProfileId, CV fileInfo);

        // CV đã được dùng trong hồ sơ ứng tuyển chưa.
        Task<bool> IsUsedInApplicationsAsync(Guid cvId);

        // Sửa tiêu đề và ngôn ngữ của CV.
        Task UpdateInfoAsync(Guid studentProfileId, Guid cvId, string title, string languageCode);

        // Thay tệp CV (chỉ khi chưa dùng để ứng tuyển). Xóa kết quả phân tích cũ, trả về đường dẫn tệp cũ để xóa trên kho.
        Task<string> ReplaceFileAsync(Guid studentProfileId, Guid cvId, CV fileInfo);

        // Chọn CV mặc định (dùng sẵn khi ứng tuyển).
        Task SetDefaultAsync(Guid studentProfileId, Guid cvId);

        // Xóa mềm CV. Nếu là CV mặc định thì CV mới nhất còn lại trở thành mặc định.
        Task DeleteAsync(Guid studentProfileId, Guid cvId);

        // Lấy các CV đang chờ AI phân tích (cho tác vụ chạy nền).
        Task<List<CV>> GetPendingParseAsync(int take);

        // Lấy các kỹ năng AI đã trích xuất từ CV.
        Task<List<CVParsedSkill>> GetParsedSkillsAsync(Guid cvId);

        // Lưu kết quả AI phân tích thành công (thay toàn bộ kỹ năng trích xuất cũ).
        Task SaveParseResultAsync(Guid cvId, string parsedText, string modelVersion, List<CVParsedSkill> parsedSkills);

        // Ghi nhận AI phân tích thất bại.
        Task MarkParseFailedAsync(Guid cvId, string modelVersion);
    }
}
