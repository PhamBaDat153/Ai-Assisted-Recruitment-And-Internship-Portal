using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository riêng cho bảng Industries.
    /// Kế thừa IRepository nên đã có sẵn GetById, GetAll, Add, Update, Remove, SaveChanges.
    /// Ở đây chỉ khai báo thêm các truy vấn đặc thù của ngành nghề.
    /// </summary>
    public interface IIndustryRepository : IRepository<Industry>
    {
        // Tìm ngành theo mã (Code). Trả về null nếu không có.
        Task<Industry?> GetByCodeAsync(string code);

        // Lấy danh sách các ngành đang hoạt động (IsActive = true), sắp xếp theo tên tiếng Việt.
        Task<List<Industry>> GetActiveAsync();
    }
}
