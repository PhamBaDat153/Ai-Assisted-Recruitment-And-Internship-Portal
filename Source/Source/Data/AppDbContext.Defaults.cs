using Microsoft.EntityFrameworkCore;
using Source.Models.Entities;

namespace Source.Data
{
    /// <summary>
    /// Phần cấu hình bổ sung cho AppDbContext, tách riêng khỏi file chính.
    ///
    /// Vấn đề: các cột BIT có DEFAULT (1) trong DB (ví dụ JobPostingSkills.IsRequired).
    /// Khi thêm mới với giá trị false, EF coi false là "chưa gán" (vì false là giá trị mặc định của bool)
    /// nên KHÔNG gửi cột đó, và DB tự điền 1 -> dữ liệu sai.
    ///
    /// Cách sửa: ValueGeneratedNever() bảo EF luôn gửi giá trị trong code xuống DB.
    /// Vì vậy khi thêm mới các entity dưới đây, phải tự gán giá trị cho các cột này.
    /// </summary>
    public partial class AppDbContext
    {
        partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
        {
            // Kỹ năng của tin tuyển dụng có thể là "ưu tiên" (IsRequired = false).
            modelBuilder.Entity<JobPostingSkill>().Property(nameof(JobPostingSkill.IsRequired)).ValueGeneratedNever();

            // Nhật ký thao tác thất bại (ví dụ đăng nhập sai) cần lưu Success = false.
            modelBuilder.Entity<AuditLog>().Property(nameof(AuditLog.Success)).ValueGeneratedNever();

            // Sinh viên có thể chọn không tìm việc / không cho AI xử lý ngay từ đầu.
            modelBuilder.Entity<StudentProfile>().Property(nameof(StudentProfile.IsOpenToWork)).ValueGeneratedNever();
            modelBuilder.Entity<StudentProfile>().Property(nameof(StudentProfile.AllowAIProcessing)).ValueGeneratedNever();

            // Tài khoản tạo từ Google bắt đầu ở PendingRoleSelection (0). Không có dòng này EF bỏ qua giá trị 0
            // (giá trị mặc định của byte) và DB tự điền DEFAULT 1 = Active -> người dùng không phải chọn vai trò.
            // Hệ quả: mọi chỗ tạo User PHẢI tự gán AccountStatus (AccountController, IdentitySeeder đều đã gán).
            modelBuilder.Entity<User>().Property(nameof(User.AccountStatus)).ValueGeneratedNever();
        }
    }
}
