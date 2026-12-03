using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IMajorService.
    /// </summary>
    public class MajorService : IMajorService
    {
        // Số kết quả tối đa trả về cho ô gợi ý tìm kiếm.
        private const int SearchLimit = 20;

        private readonly IMajorRepository _majorRepository;

        public MajorService(IMajorRepository majorRepository)
        {
            _majorRepository = majorRepository;
        }

        // Lấy danh sách đang hoạt động.
        public async Task<List<Major>> GetActiveAsync()
        {
            List<Major> items = await _majorRepository.GetActiveAsync();
            return items;
        }

        // Tìm theo từ khóa.
        public async Task<List<Major>> SearchAsync(string keyword)
        {
            // Từ khóa rỗng thì không tìm, trả về danh sách trống.
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return new List<Major>();
            }

            List<Major> items = await _majorRepository.SearchAsync(keyword.Trim(), SearchLimit);
            return items;
        }

        // Lấy một bản ghi theo Id.
        public async Task<Major?> GetByIdAsync(Guid id)
        {
            Major? item = await _majorRepository.GetByIdAsync(id);
            return item;
        }

        // Thêm mới.
        public async Task<Major> CreateAsync(string? code, string nameVi, string? nameEn)
        {
            // Bước 1: mã ngành không bắt buộc; nếu có thì chuẩn hóa (bỏ khoảng trắng thừa, viết hoa).
            string? normalizedCode = null;
            if (!string.IsNullOrWhiteSpace(code))
            {
                normalizedCode = code.Trim().ToUpperInvariant();
            }

            // Bước 2: nếu có mã thì kiểm tra trùng (DB có UNIQUE trên Code khi Code khác NULL).
            if (normalizedCode != null)
            {
                Major? existing = await _majorRepository.GetByCodeAsync(normalizedCode);
                if (existing != null)
                {
                    throw new InvalidOperationException("Mã '" + normalizedCode + "' đã tồn tại.");
                }
            }

            // Bước 3: tạo đối tượng mới. Id, CreatedAt, IsActive do hệ thống / DB tự gán.
            Major newMajor = new Major();
            newMajor.Code = normalizedCode;
            newMajor.NameVi = nameVi.Trim();
            newMajor.NameEn = TextHelper.TrimOrNull(nameEn);

            // Bước 4: lưu xuống DB.
            await _majorRepository.AddAsync(newMajor);
            await _majorRepository.SaveChangesAsync();
            return newMajor;
        }

        // Cập nhật thông tin.
        public async Task UpdateAsync(Guid id, string nameVi, string? nameEn)
        {
            // Bước 1: tìm bản ghi; báo lỗi nếu không có.
            Major? major = await _majorRepository.GetByIdAsync(id);
            if (major == null)
            {
                throw new KeyNotFoundException("Không tìm thấy dữ liệu.");
            }

            // Bước 2: gán giá trị mới rồi lưu.
            major.NameVi = nameVi.Trim();
            major.NameEn = TextHelper.TrimOrNull(nameEn);
            await _majorRepository.SaveChangesAsync();
        }

        // Bật / tắt trạng thái hoạt động.
        public async Task SetActiveAsync(Guid id, bool isActive)
        {
            Major? major = await _majorRepository.GetByIdAsync(id);
            if (major == null)
            {
                throw new KeyNotFoundException("Không tìm thấy dữ liệu.");
            }

            major.IsActive = isActive;
            await _majorRepository.SaveChangesAsync();
        }
    }
}
