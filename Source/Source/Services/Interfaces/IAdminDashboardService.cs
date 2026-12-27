using Source.Models.ViewModels;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Tổng hợp số liệu cho trang Tổng quan hệ thống của Admin.
    /// </summary>
    public interface IAdminDashboardService
    {
        // periodKey: "4w" | "3m" | "6m"; giá trị khác thì dùng "4w".
        // actionsPage: trang của khối "Thao tác quản trị gần đây"; ngoài phạm vi thì lấy trang gần nhất.
        Task<AdminDashboardViewModel> GetAsync(string? periodKey, int actionsPage);
    }
}
