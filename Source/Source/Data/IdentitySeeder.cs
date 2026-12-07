using Microsoft.AspNetCore.Identity;   // RoleManager, UserManager
using Source.Constants;                // AppRoles, AccountStatuses
using Source.Models.Entities;          // User, Role

namespace Source.Data
{
    // Tạo dữ liệu xác thực tối thiểu khi app khởi động.
    // "Idempotent": chạy bao nhiêu lần cũng được, chỉ tạo phần còn thiếu.
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
        {
            // Lấy service Identity từ DI (phải lấy trong một scope vì chúng là Scoped).
            var roleManager = services.GetRequiredService<RoleManager<Role>>();
            var userManager = services.GetRequiredService<UserManager<User>>();

            // ---------- 1. Vai trò ----------
            foreach (var name in new[] { AppRoles.Admin, AppRoles.Employer, AppRoles.Student })
            {
                // RoleExistsAsync so theo NormalizedName (ADMIN, EMPLOYER, STUDENT).
                if (!await roleManager.RoleExistsAsync(name))
                    // Id do EF tự sinh UUIDv7 khi Add(); NormalizedName do RoleManager tự điền.
                    await roleManager.CreateAsync(new Role { Name = name });
            }

            // ---------- 2. Admin đầu tiên ----------
            // Đọc từ User Secrets (dotnet user-secrets), KHÔNG ghi mật khẩu vào appsettings.json / Git.
            var email = config["SeedAdmin:Email"];
            var password = config["SeedAdmin:Password"];

            // Chưa cấu hình thì bỏ qua (máy đã chạy SeedData.sql có sẵn admin@example.com).
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

            // Đã có tài khoản với email này thì không tạo lại.
            if (await userManager.FindByEmailAsync(email) != null) return;

            var admin = new User
            {
                UserName = email,                         // Identity bắt buộc UserName; dùng luôn email
                Email = email,
                EmailConfirmed = true,                    // Admin không cần bấm link xác nhận
                AccountStatus = AccountStatuses.Active,   // 1 = đang hoạt động
                CreatedAt = DateTime.UtcNow               // luôn lưu giờ UTC
            };

            // CreateAsync: kiểm tra chính sách mật khẩu (cấu hình trong Program.cs), băm PBKDF2, rồi INSERT vào Users.
            var result = await userManager.CreateAsync(admin, password);

            // Tạo thành công mới gán vai trò (INSERT vào UserRoles).
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }
    }
}
