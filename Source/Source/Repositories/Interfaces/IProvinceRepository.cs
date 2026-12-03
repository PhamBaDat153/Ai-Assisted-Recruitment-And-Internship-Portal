using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Provinces (tỉnh / thành phố). Khóa chính là Code (int).
    /// </summary>
    public interface IProvinceRepository : IRepository<Province>
    {
        // Lấy các tỉnh / thành phố còn sử dụng, sắp xếp theo tên.
        Task<List<Province>> GetActiveAsync();
    }
}
