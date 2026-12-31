using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Models.ViewModels;

namespace Source.Services;

public sealed class AdminUserService(AppDbContext db, UserManager<User> users)
{
    // Tìm tài khoản theo email, họ tên hoặc Id; lọc vai trò, trạng thái; mới tạo xếp trước, mỗi trang 25 dòng.
    public Task<PagedResult<AdminUserRow>> SearchAsync(string? keyword, string? role, byte? status, int page)
    {
        var roles = from membership in db.UserRoles
                    join entry in db.Roles on membership.RoleId equals entry.Id
                    select new { membership.UserId, entry.Name };

        IQueryable<User> query = db.Users.AsNoTracking();
        if (keyword is not null)
        {
            Guid? accountId = Guid.TryParse(keyword, out Guid parsedId) ? parsedId : null;
            query = query.Where(user => user.Email!.Contains(keyword) ||
                user.Id == accountId ||
                (user.StudentProfile != null && user.StudentProfile.FullName.Contains(keyword)) ||
                (user.EmployerProfile != null && user.EmployerProfile.FullName.Contains(keyword)));
        }
        if (role is not null)
            query = query.Where(user => roles.Any(entry => entry.UserId == user.Id && entry.Name == role));
        if (status.HasValue)
            query = query.Where(user => user.AccountStatus == status);

        var rows = query.Select(user => new AdminUserRow
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.StudentProfile != null ? user.StudentProfile.FullName :
                user.EmployerProfile != null ? user.EmployerProfile.FullName : null,
            Roles = roles.Where(entry => entry.UserId == user.Id).OrderBy(entry => entry.Name)
                .Select(entry => entry.Name!).ToArray(),
            Status = user.AccountStatus,
            EmailConfirmed = user.EmailConfirmed,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            DeletedAt = user.DeletedAt
        });
        return PagedResult<AdminUserRow>.LoadAsync(rows.OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id), page, 25);
    }

    // Đình chỉ / khôi phục tài khoản. Cách chạy:
    // 1. Không cho thao tác lên chính mình hoặc tài khoản Admin.
    // 2. Đổi trạng thái và SecurityStamp để các phiên đang đăng nhập bị thoát.
    // Trả về false nếu tài khoản đã ở trạng thái đó.
    public async Task<bool> SetSuspendedAsync(Guid id, Guid adminId, bool suspend)
    {
        User user = await users.FindByIdAsync(id.ToString()) ??
            throw new KeyNotFoundException("Không tìm thấy người dùng.");
        if (user.Id == adminId || await users.IsInRoleAsync(user, AppRoles.Admin))
            throw new InvalidOperationException("Không thể đình chỉ hoặc khôi phục tài khoản quản trị tại đây.");

        if (user.DeletedAt.HasValue || user.AccountStatus is not (AccountStatuses.Active or AccountStatuses.Suspended))
            throw new InvalidOperationException("Trạng thái tài khoản hiện tại không cho phép thao tác này.");

        byte target = suspend ? AccountStatuses.Suspended : AccountStatuses.Active;
        if (user.AccountStatus == target) return false;

        user.AccountStatus = target;
        user.UpdatedAt = DateTime.UtcNow;
        // Identity lưu trạng thái cùng SecurityStamp trong một lần SaveChanges.
        IdentityResult result = await users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("Không thể lưu trạng thái tài khoản. Hãy tải lại danh sách và thử lại.");

        return true;
    }
}
