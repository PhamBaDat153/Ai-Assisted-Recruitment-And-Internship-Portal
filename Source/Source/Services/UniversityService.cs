using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IUniversityService.
    /// </summary>
    public class UniversityService : IUniversityService
    {
        // Số kết quả tối đa trả về cho ô gợi ý tìm kiếm.
        private const int SearchLimit = 20;

        private readonly IUniversityRepository _universityRepository;

        public UniversityService(IUniversityRepository universityRepository)
        {
            _universityRepository = universityRepository;
        }

        // Lấy danh sách đang hoạt động.
        public async Task<List<University>> GetActiveAsync()
        {
            List<University> items = await _universityRepository.GetActiveAsync();
            return items;
        }

        // Tìm theo từ khóa.
        public async Task<List<University>> SearchAsync(string keyword)
        {
            // Từ khóa rỗng thì không tìm, trả về danh sách trống.
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return new List<University>();
            }

            List<University> items = await _universityRepository.SearchAsync(keyword.Trim(), SearchLimit);
            return items;
        }

        // Lấy một bản ghi theo Id.
        public async Task<University?> GetByIdAsync(Guid id)
        {
            University? item = await _universityRepository.GetByIdAsync(id);
            return item;
        }

        // Thêm mới.
        public async Task<University> CreateAsync(string code, string nameVi, string? nameEn, int? provinceCode)
        {
            // Bước 1: chuẩn hóa mã: bỏ khoảng trắng thừa, viết hoa.
            string normalizedCode = code.Trim().ToUpperInvariant();

            // Bước 2: kiểm tra trùng mã (cột Code là UNIQUE).
            University? existing = await _universityRepository.GetByCodeAsync(normalizedCode);
            if (existing != null)
            {
                throw new InvalidOperationException("Mã '" + normalizedCode + "' đã tồn tại.");
            }

            // Bước 3: tạo đối tượng mới. Id, CreatedAt, IsActive do hệ thống / DB tự gán.
            University newUniversity = new University();
            newUniversity.Code = normalizedCode;
            newUniversity.NameVi = nameVi.Trim();
            newUniversity.NameEn = TextHelper.TrimOrNull(nameEn);
            newUniversity.ProvinceCode = provinceCode;

            // Bước 4: lưu xuống DB.
            await _universityRepository.AddAsync(newUniversity);
            await _universityRepository.SaveChangesAsync();
            return newUniversity;
        }

        // Cập nhật thông tin.
        public async Task UpdateAsync(Guid id, string nameVi, string? nameEn, int? provinceCode)
        {
            // Bước 1: tìm bản ghi; báo lỗi nếu không có.
            University? university = await _universityRepository.GetByIdAsync(id);
            if (university == null)
            {
                throw new KeyNotFoundException("Không tìm thấy dữ liệu.");
            }

            // Bước 2: gán giá trị mới rồi lưu.
            university.NameVi = nameVi.Trim();
            university.NameEn = TextHelper.TrimOrNull(nameEn);
            university.ProvinceCode = provinceCode;
            await _universityRepository.SaveChangesAsync();
        }

        // Bật / tắt trạng thái hoạt động.
        public async Task SetActiveAsync(Guid id, bool isActive)
        {
            University? university = await _universityRepository.GetByIdAsync(id);
            if (university == null)
            {
                throw new KeyNotFoundException("Không tìm thấy dữ liệu.");
            }

            university.IsActive = isActive;
            await _universityRepository.SaveChangesAsync();
        }
    }
}
