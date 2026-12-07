using Microsoft.AspNetCore.Authorization;   // IAuthorizationRequirement, AuthorizationHandler
using Microsoft.AspNetCore.Identity;        // UserManager
using Source.Models.Entities;               // User
using Source.Services.Interfaces;           // IEmployerProfileService

namespace Source.Authorization
{
    // "Yêu cầu" rỗng: chỉ là cái tên để policy "ApprovedEmployer" tham chiếu; logic nằm trong handler bên dưới.
    public class ApprovedEmployerRequirement : IAuthorizationRequirement { }

    // Handler: ASP.NET gọi khi gặp policy có ApprovedEmployerRequirement.
    // Chỉ đọc Id người dùng rồi hỏi service; điều kiện cụ thể nằm ở EmployerProfileService.IsApprovedEmployerAsync.
    // Đăng ký Scoped trong Program.cs nên nhận được service dùng DbContext.
    public class ApprovedEmployerHandler(
        UserManager<User> userManager,
        IEmployerProfileService employerProfiles,
        ILogger<ApprovedEmployerHandler> logger) : AuthorizationHandler<ApprovedEmployerRequirement>
    {
        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context, ApprovedEmployerRequirement requirement)
        {
            try
            {
                // Lấy Id user từ claim trong cookie (không truy vấn DB).
                var userId = userManager.GetUserId(context.User);
                if (userId == null || !Guid.TryParse(userId, out var id)) return;   // không gọi Succeed = bị từ chối

                if (await employerProfiles.IsApprovedEmployerAsync(id))
                    context.Succeed(requirement);
            }
            catch (Exception ex)
            {
                // Lỗi khi tra cứu -> KHÔNG cho qua (an toàn hơn là mở nhầm), ghi log để kiểm tra.
                logger.LogError(ex, "Lỗi khi kiểm tra quyền ApprovedEmployer");
            }
        }
    }
}
