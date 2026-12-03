using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IExportLogService.
    /// </summary>
    public class ExportLogService : IExportLogService
    {
        private readonly IExportLogRepository _exportLogRepository;

        public ExportLogService(IExportLogRepository exportLogRepository)
        {
            _exportLogRepository = exportLogRepository;
        }

        // Ghi lại một lần xuất dữ liệu.
        public async Task LogAsync(Guid userId, Guid? companyId, Guid? jobPostingId, byte exportType, byte format, int rowCount, string? filterJson)
        {
            // Bước 1: kiểm tra theo ràng buộc của DB.
            if (exportType < 1 || exportType > 2)
            {
                throw new ArgumentException("Loại dữ liệu xuất không hợp lệ.");
            }
            if (format < 1 || format > 2)
            {
                throw new ArgumentException("Định dạng tệp không hợp lệ.");
            }

            // Bước 2: tạo và lưu. ExportedAt do DB tự gán.
            ExportLog log = new ExportLog();
            log.UserId = userId;
            log.CompanyId = companyId;
            log.JobPostingId = jobPostingId;
            log.ExportType = exportType;
            log.Format = format;
            log.RowCount = rowCount;
            log.FilterJson = filterJson;

            await _exportLogRepository.AddAsync(log);
            await _exportLogRepository.SaveChangesAsync();
        }

        // Lấy các lần xuất của người dùng.
        public async Task<List<ExportLog>> GetByUserAsync(Guid userId)
        {
            List<ExportLog> logs = await _exportLogRepository.GetByUserAsync(userId);
            return logs;
        }

        // Lấy các lần xuất của công ty.
        public async Task<List<ExportLog>> GetByCompanyAsync(Guid companyId)
        {
            List<ExportLog> logs = await _exportLogRepository.GetByCompanyAsync(companyId);
            return logs;
        }
    }
}
