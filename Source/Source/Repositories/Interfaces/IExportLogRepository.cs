using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng ExportLogs (nhật ký xuất dữ liệu ra Excel / PDF, chỉ thêm, không sửa).
    /// </summary>
    public interface IExportLogRepository : IRepository<ExportLog>
    {
        // Lấy các lần xuất dữ liệu của một người dùng, mới nhất trước.
        Task<List<ExportLog>> GetByUserAsync(Guid userId);

        // Lấy các lần xuất dữ liệu của một công ty, mới nhất trước.
        Task<List<ExportLog>> GetByCompanyAsync(Guid companyId);
    }
}
