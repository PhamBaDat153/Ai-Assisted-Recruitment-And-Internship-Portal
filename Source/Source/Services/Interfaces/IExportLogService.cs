using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ nhật ký xuất dữ liệu (danh sách ứng viên, thống kê) ra Excel / PDF, phục vụ kiểm toán dữ liệu cá nhân.
    /// Việc tạo tệp Excel / PDF nằm ở nơi khác; sau khi xuất xong thì gọi LogAsync để ghi lại.
    /// </summary>
    public interface IExportLogService
    {
        // Ghi lại một lần xuất dữ liệu.
        Task LogAsync(Guid userId, Guid? companyId, Guid? jobPostingId, byte exportType, byte format, int rowCount, string? filterJson);

        // Lấy các lần xuất dữ liệu của một người dùng.
        Task<List<ExportLog>> GetByUserAsync(Guid userId);

        // Lấy các lần xuất dữ liệu của một công ty.
        Task<List<ExportLog>> GetByCompanyAsync(Guid companyId);
    }
}
