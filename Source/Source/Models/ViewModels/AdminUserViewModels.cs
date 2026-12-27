using Source.Constants;
using Source.Models.Search;

namespace Source.Models.ViewModels;

public sealed class AdminUserRow
{
    public Guid Id { get; init; }
    public string? Email { get; init; }
    public string? FullName { get; init; }
    public string[] Roles { get; init; } = [];
    public byte Status { get; init; }
    public bool EmailConfirmed { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? LastLoginAt { get; init; }
    public DateTime? DeletedAt { get; init; }

    public bool CanChangeStatus => DeletedAt is null && !Roles.Contains(AppRoles.Admin) &&
        Status is AccountStatuses.Active or AccountStatuses.Suspended;

    public static string StatusLabel(byte status) => status switch
    {
        AccountStatuses.PendingRoleSelection => "Chờ chọn vai trò",
        AccountStatuses.Active => "Đang hoạt động",
        AccountStatuses.Suspended => "Đình chỉ",
        AccountStatuses.Deactivated => "Đã vô hiệu hóa",
        _ => "Chưa xác định"
    };

    public static string RoleLabel(string role) => role switch
    {
        AppRoles.Admin => "Quản trị viên",
        AppRoles.Employer => "Nhà tuyển dụng",
        AppRoles.Student => "Sinh viên",
        _ => role
    };
}

public sealed record AdminUserListViewModel(
    PagedResult<AdminUserRow> Results, string? Keyword, string? Role, byte? Status);
