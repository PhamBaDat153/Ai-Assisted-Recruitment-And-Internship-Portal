using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Repositories
{
    /// <summary>
    /// Cài đặt ICompanyRepository.
    /// </summary>
    public class CompanyRepository : Repository<Company>, ICompanyRepository
    {
        public CompanyRepository(AppDbContext context) : base(context)
        {
        }

        // Ghi đè hàm chung: công ty đã xóa mềm được coi như không tồn tại.
        public override async Task<Company?> GetByIdAsync(object id)
        {
            Company? company = await _dbSet.FindAsync(id);
            if (company != null && company.DeletedAt != null)
            {
                return null;
            }
            return company;
        }

        // Ghi đè hàm chung: chỉ lấy công ty chưa bị xóa.
        public override async Task<List<Company>> GetAllAsync()
        {
            IQueryable<Company> query =
                from company in _dbSet
                where company.DeletedAt == null
                orderby company.NameVi
                select company;

            List<Company> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy công ty kèm dữ liệu liên quan.
        public async Task<Company?> GetDetailAsync(Guid id)
        {
            // Bước 1: lọc theo Id và chưa bị xóa.
            IQueryable<Company> query =
                from company in _dbSet
                where company.Id == id && company.DeletedAt == null
                select company;

            // Bước 2: Include nạp thêm các bảng liên quan (tương đương JOIN) để hiển thị tên ngành, tỉnh, phường.
            Company? result = await query
                .Include(nameof(Company.Industry))
                .Include(nameof(Company.ProvinceCodeNavigation))
                .Include(nameof(Company.WardCodeNavigation))
                .Include(nameof(Company.CreatedByUser))
                .FirstOrDefaultAsync();
            return result;
        }

        // Tìm công ty theo mã số thuế.
        public async Task<Company?> GetByTaxIdAsync(string taxIdentificationNumber)
        {
            // Không lọc DeletedAt: mã số thuế là UNIQUE trên cả công ty đã xóa, nên vẫn phải phát hiện trùng.
            IQueryable<Company> query =
                from company in _dbSet
                where company.TaxIdentificationNumber == taxIdentificationNumber
                select company;

            Company? result = await query.FirstOrDefaultAsync();
            return result;
        }

        // Lấy các công ty do một tài khoản đăng ký.
        public async Task<List<Company>> GetByCreatorAsync(Guid createdByUserId)
        {
            IQueryable<Company> query =
                from company in _dbSet
                where company.CreatedByUserId == createdByUserId && company.DeletedAt == null
                orderby company.CreatedAt descending
                select company;

            List<Company> result = await query.AsNoTracking().ToListAsync();
            return result;
        }

        // Lấy các công ty theo trạng thái xác minh.
        public async Task<List<Company>> GetByVerificationStatusAsync(byte verificationStatus)
        {
            // Sắp xếp cũ nhất trước để quản trị viên duyệt theo thứ tự gửi.
            IQueryable<Company> query =
                from company in _dbSet
                where company.VerificationStatus == verificationStatus && company.DeletedAt == null
                orderby company.CreatedAt
                select company;

            List<Company> result = await query.Include(nameof(Company.Industry)).AsNoTracking().ToListAsync();
            return result;
        }

        // Tìm công ty cho trang quản trị.
        public async Task<List<Company>> SearchAsync(byte? verificationStatus, string? keyword, int take)
        {
            // Bước 1: chỉ lấy công ty chưa bị xóa.
            IQueryable<Company> query =
                from company in _dbSet
                where company.DeletedAt == null
                select company;

            // Bước 2: lọc theo trạng thái nếu có chọn.
            if (verificationStatus != null)
            {
                query = query.Where(company => company.VerificationStatus == verificationStatus.Value);
            }

            // Bước 3: lọc theo từ khóa. Mã số thuế lưu không có khoảng trắng nên bỏ khoảng trắng khi so sánh.
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string text = keyword.Trim();
                string taxText = text.Replace(" ", "");
                query = query.Where(company =>
                    company.NameVi.Contains(text)
                    || (company.NameEn != null && company.NameEn.Contains(text))
                    || (company.ShortName != null && company.ShortName.Contains(text))
                    || company.TaxIdentificationNumber.Contains(taxText));
            }

            // Bước 4: cũ nhất trước để quản trị viên duyệt theo thứ tự gửi.
            List<Company> result = await query
                .OrderBy(company => company.CreatedAt)
                .Take(take)
                .Include(nameof(Company.Industry))
                .Include(nameof(Company.ProvinceCodeNavigation))
                .AsNoTracking()
                .ToListAsync();
            return result;
        }

        // Đếm công ty theo trạng thái xác minh.
        public async Task<Dictionary<byte, int>> CountByVerificationStatusAsync()
        {
            var query =
                from company in _dbSet
                where company.DeletedAt == null
                group company by company.VerificationStatus into statusGroup
                select new { Status = statusGroup.Key, Total = statusGroup.Count() };

            Dictionary<byte, int> result = await query.ToDictionaryAsync(row => row.Status, row => row.Total);
            return result;
        }
    }
}
