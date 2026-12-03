using Source.Models.Entities;

namespace Source.Repositories.Interfaces
{
    /// <summary>
    /// Repository cho bảng Wards (phường / xã). Khóa chính là Code (int).
    /// </summary>
    public interface IWardRepository : IRepository<Ward>
    {
        // Lấy các phường / xã còn sử dụng của một tỉnh, sắp xếp theo tên.
        Task<List<Ward>> GetActiveByProvinceAsync(int provinceCode);
    }
}
