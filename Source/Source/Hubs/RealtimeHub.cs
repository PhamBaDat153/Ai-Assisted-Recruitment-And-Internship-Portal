using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;

namespace Source.Hubs
{
    /// <summary>
    /// Hub SignalR dùng chung cho thông báo thời gian thực (dòng 72–73)
    /// và nhắn tin trong đơn ứng tuyển (dòng 71).
    /// </summary>
    [Authorize]
    public class RealtimeHub : Hub
    {
        private readonly IApplicationRepository _applicationRepository;
        private readonly IEmployerProfileRepository _employerProfileRepository;
        private readonly ICompanyRecruiterRepository _recruiterRepository;

        public RealtimeHub(
            IApplicationRepository applicationRepository,
            IEmployerProfileRepository employerProfileRepository,
            ICompanyRecruiterRepository recruiterRepository)
        {
            _applicationRepository = applicationRepository;
            _employerProfileRepository = employerProfileRepository;
            _recruiterRepository = recruiterRepository;
        }

        public static string GetApplicationGroup(Guid applicationId) => $"app:{applicationId:N}";

        public async Task JoinApplicationThread(Guid applicationId)
        {
            if (!TryGetCurrentUserId(out Guid userId))
            {
                throw new HubException("Bạn chưa đăng nhập.");
            }

            await GetAccessibleApplicationAsync(applicationId, userId);
            await Groups.AddToGroupAsync(Context.ConnectionId, GetApplicationGroup(applicationId));
        }

        public Task LeaveApplicationThread(Guid applicationId)
        {
            return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetApplicationGroup(applicationId));
        }

        public async Task NotifyTyping(Guid applicationId, bool isTyping)
        {
            if (!TryGetCurrentUserId(out Guid userId))
            {
                return;
            }

            var access = await GetAccessibleApplicationAsync(applicationId, userId);
            await Clients.OthersInGroup(GetApplicationGroup(applicationId))
                .SendAsync(RealtimeEvents.UserTyping, new
                {
                    applicationId,
                    userId,
                    senderName = access.ViewerName,
                    isTyping
                });
        }

        private bool TryGetCurrentUserId(out Guid userId)
        {
            return Guid.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
        }

        private async Task<(Application Application, string ViewerName)> GetAccessibleApplicationAsync(Guid applicationId, Guid userId)
        {
            Application? application = await _applicationRepository.GetDetailAsync(applicationId);
            if (application == null)
            {
                throw new HubException("Không tìm thấy hồ sơ ứng tuyển.");
            }

            if (application.StudentProfile != null && application.StudentProfile.UserId == userId)
            {
                string studentName = string.IsNullOrWhiteSpace(application.StudentProfile.FullName)
                    ? "Ứng viên"
                    : application.StudentProfile.FullName.Trim();
                return (application, studentName);
            }

            EmployerProfile? employerProfile = await _employerProfileRepository.GetByUserIdAsync(userId);
            if (employerProfile != null)
            {
                CompanyRecruiter? membership = await _recruiterRepository.GetCurrentByEmployerAsync(employerProfile.Id);
                bool isApprovedMember = membership != null
                    && application.JobPosting != null
                    && membership.CompanyId == application.JobPosting.CompanyId
                    && membership.JoinStatus == RecruiterJoinStatuses.Active
                    && membership.Company?.VerificationStatus == CompanyVerificationStatuses.Approved;

                if (isApprovedMember)
                {
                    string employerName = string.IsNullOrWhiteSpace(employerProfile.FullName)
                        ? "Nhà tuyển dụng"
                        : employerProfile.FullName.Trim();
                    return (application, employerName);
                }
            }

            throw new HubException("Bạn không có quyền truy cập cuộc trò chuyện này.");
        }
    }
}