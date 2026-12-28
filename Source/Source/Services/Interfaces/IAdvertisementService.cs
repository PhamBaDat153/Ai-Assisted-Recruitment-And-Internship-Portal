using Source.Models.Entities;
using Source.Models.ViewModels;

namespace Source.Services.Interfaces
{
    public interface IAdvertisementService
    {
        // ===== Trang công khai =====

        // Quảng cáo hiện ở một vị trí trong lần tải trang này. Trong cùng một trang, một quảng cáo chỉ hiện một lần.
        Task<IReadOnlyList<Advertisement>> GetForSlotAsync(byte slotCode);

        // Cộng một lượt xem cho mỗi quảng cáo đang chạy trong danh sách.
        Task CountViewsAsync(IReadOnlyCollection<Guid> advertisementIds);

        // Địa chỉ đích của quảng cáo đang chạy (null nếu không còn chạy); countClick = false thì chỉ tra địa chỉ.
        Task<string?> OpenAsync(Guid advertisementId, bool countClick);

        // ===== Trang quản trị =====

        Task<AdminAdListViewModel> SearchAsync(AdminAdFilters filters);

        // Đặt số quảng cáo hiện cùng lúc cho từng vị trí (mã vị trí -> số lượng).
        Task SetSlotLimitsAsync(IReadOnlyDictionary<byte, byte> limits);

        // Dữ liệu form thêm / sửa. input khác null khi hiện lại form có lỗi. Trả về null nếu không tìm thấy quảng cáo.
        Task<AdminAdEditViewModel?> CreateFormAsync(Guid? id, AdvertisementInput? input = null);

        // Tải ảnh mới (nếu có) rồi lưu. Thiếu ảnh hoặc ảnh không hợp lệ thì ném ArgumentException.
        Task SaveAsync(Guid? id, AdvertisementInput input);

        Task SetEnabledAsync(Guid id, bool isEnabled);

        Task DeleteAsync(Guid id);
    }
}
