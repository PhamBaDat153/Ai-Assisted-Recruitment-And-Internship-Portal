using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ địa giới hành chính (tỉnh / thành phố, phường / xã). Chỉ đọc:
    /// dữ liệu được đồng bộ từ provinces.open-api.vn, ứng dụng không tự thêm / sửa.
    /// </summary>
    public interface ILocationService
    {
        // Lấy danh sách tỉnh / thành phố (dùng cho dropdown).
        Task<List<Province>> GetProvincesAsync();

        // Lấy danh sách phường / xã của một tỉnh (dropdown phụ thuộc vào tỉnh đã chọn).
        Task<List<Ward>> GetWardsAsync(int provinceCode);

        // Kiểm tra phường / xã có thuộc tỉnh đã chọn không (dùng khi lưu địa chỉ).
        Task<bool> IsWardInProvinceAsync(int wardCode, int provinceCode);
    }
}
