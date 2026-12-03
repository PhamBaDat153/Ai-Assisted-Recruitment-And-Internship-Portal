using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IIndustryService: chứa nghiệp vụ (kiểm tra trùng mã, chuẩn hóa dữ liệu, ...).
    /// Việc đọc / ghi DB được giao cho IIndustryRepository.
    /// </summary>
    public class IndustryService : IIndustryService
    {
        // Repository dùng để đọc / ghi bảng Industries.
        private readonly IIndustryRepository _industryRepository;

        // Hàm khởi tạo: IIndustryRepository được Dependency Injection tự truyền vào.
        public IndustryService(IIndustryRepository industryRepository)
        {
            _industryRepository = industryRepository;
        }

        // Lấy danh sách ngành đang hoạt động.
        public async Task<List<Industry>> GetActiveAsync()
        {
            // Không có nghiệp vụ gì thêm, chỉ gọi xuống repository.
            List<Industry> industries = await _industryRepository.GetActiveAsync();
            return industries;
        }

        // Lấy một ngành theo Id.
        public async Task<Industry?> GetByIdAsync(Guid id)
        {
            Industry? industry = await _industryRepository.GetByIdAsync(id);
            return industry;
        }

        // Tạo ngành mới.
        public async Task<Industry> CreateAsync(string code, string nameVi, string nameEn)
        {
            // Bước 1: chuẩn hóa mã ngành: bỏ khoảng trắng thừa và viết hoa (ví dụ " it " -> "IT").
            string normalizedCode = code.Trim().ToUpperInvariant();

            // Bước 2: kiểm tra mã ngành đã tồn tại chưa (cột Code có ràng buộc UNIQUE trong DB).
            Industry? existingIndustry = await _industryRepository.GetByCodeAsync(normalizedCode);
            if (existingIndustry != null)
            {
                throw new InvalidOperationException("Mã ngành '" + normalizedCode + "' đã tồn tại.");
            }

            // Bước 3: tạo đối tượng mới.
            // Không cần gán Id: UuidV7ValueGenerator tự sinh khi Add.
            // Không cần gán CreatedAt, IsActive: DB tự gán giá trị mặc định.
            Industry newIndustry = new Industry();
            newIndustry.Code = normalizedCode;
            newIndustry.NameVi = nameVi.Trim();
            newIndustry.NameEn = nameEn.Trim();

            // Bước 4: đánh dấu thêm mới rồi ghi xuống DB.
            await _industryRepository.AddAsync(newIndustry);
            await _industryRepository.SaveChangesAsync();

            return newIndustry;
        }

        // Cập nhật tên ngành.
        public async Task UpdateAsync(Guid id, string nameVi, string nameEn)
        {
            // Bước 1: tìm ngành cần sửa; báo lỗi nếu không có.
            Industry? industry = await _industryRepository.GetByIdAsync(id);
            if (industry == null)
            {
                throw new KeyNotFoundException("Không tìm thấy ngành.");
            }

            // Bước 2: gán giá trị mới.
            industry.NameVi = nameVi.Trim();
            industry.NameEn = nameEn.Trim();

            // Bước 3: ghi xuống DB.
            // Không cần gọi Update() vì entity lấy bằng GetByIdAsync đã được EF theo dõi.
            await _industryRepository.SaveChangesAsync();
        }

        // Bật / tắt trạng thái hoạt động của ngành.
        public async Task SetActiveAsync(Guid id, bool isActive)
        {
            // Bước 1: tìm ngành; báo lỗi nếu không có.
            Industry? industry = await _industryRepository.GetByIdAsync(id);
            if (industry == null)
            {
                throw new KeyNotFoundException("Không tìm thấy ngành.");
            }

            // Bước 2: đổi trạng thái rồi ghi xuống DB.
            industry.IsActive = isActive;
            await _industryRepository.SaveChangesAsync();
        }
    }
}
