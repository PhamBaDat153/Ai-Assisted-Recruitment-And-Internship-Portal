using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt IApplicationRepository.
    /// </summary>
    public class ApplicationRepository : Repository<Application>, IApplicationRepository
    {
        public ApplicationRepository(AppDbContext context) : base(context)
        {
        }

        // Tìm hồ sơ của một sinh viên cho một tin.
        public async Task<Application?> GetByStudentAndPostingAsync(Guid studentProfileId, Guid jobPostingId)
        {
            IQueryable<Application> query =
                from application in _dbSet
                where application.StudentProfileId == studentProfileId && application.JobPostingId == jobPostingId
                select application;

            Application? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy các hồ sơ của một sinh viên.
        public async Task<List<Application>> GetByStudentAsync(Guid studentProfileId)
        {
            IQueryable<Application> query =
                from application in _dbSet
                where application.StudentProfileId == studentProfileId
                orderby application.SubmittedAt descending
                select application;

            // "JobPosting.Company": nạp tin tuyển dụng rồi nạp tiếp công ty của tin đó.
            List<Application> result = await query
                .Include(nameof(Application.CurrentStatus))
                .Include(nameof(Application.JobPosting) + "." + nameof(JobPosting.Company))
                .Include(nameof(Application.JobPosting) + "." + nameof(JobPosting.JobPostingTranslations))
                .Include(application => application.Interviews).ThenInclude(round => round.InterviewSlots)
                .Include(application => application.Interviews).ThenInclude(round => round.SelectedSlot)
                .Include(application => application.ApplicationStatusHistories.Where(item => item.ToStatusId == item.Application.CurrentStatusId))
                .AsSplitQuery()
                .AsNoTracking()
                .ToListAsync();
            return result;
        }

        // Lấy các hồ sơ nộp vào một tin.
        public async Task<List<Application>> GetByJobPostingAsync(Guid jobPostingId, byte? statusId)
        {
            // Bước 1: lọc theo tin tuyển dụng.
            IQueryable<Application> query =
                from application in _dbSet
                where application.JobPostingId == jobPostingId
                select application;

            // Bước 2: nếu có chọn trạng thái thì lọc thêm.
            if (statusId != null)
            {
                query = from application in query where application.CurrentStatusId == statusId.Value select application;
            }

            // Bước 3: sắp xếp hồ sơ nộp sớm trước, nạp thông tin sinh viên và trạng thái.
            query = from application in query orderby application.SubmittedAt select application;

            List<Application> result = await query
                .Include(nameof(Application.StudentProfile))
                .Include(nameof(Application.CurrentStatus))
                .Include(nameof(Application.CV))
                // Các vòng phỏng vấn và dòng lịch sử mới nhất: đủ để biết hồ sơ đang ở bước nào, chờ việc gì.
                .Include(application => application.Interviews).ThenInclude(round => round.InterviewSlots)
                .Include(application => application.Interviews).ThenInclude(round => round.SelectedSlot)
                .Include(application => application.ApplicationStatusHistories.Where(item => item.ToStatusId == item.Application.CurrentStatusId))
                .AsSplitQuery()
                .AsNoTracking()
                .ToListAsync();
            return result;
        }

        // Lấy hồ sơ đầy đủ.
        public async Task<Application?> GetDetailAsync(Guid id)
        {
            IQueryable<Application> query =
                from application in _dbSet
                where application.Id == id
                select application;

            Application? result = await query
                .Include(nameof(Application.StudentProfile))
                .Include(nameof(Application.CV))
                .Include(nameof(Application.CurrentStatus))
                .Include(nameof(Application.JobPosting) + "." + nameof(JobPosting.Company))
                .Include(nameof(Application.JobPosting) + "." + nameof(JobPosting.JobPostingTranslations))
                .AsSplitQuery()
                .FirstOrDefaultAsync();
            return result;
        }
    }
}
