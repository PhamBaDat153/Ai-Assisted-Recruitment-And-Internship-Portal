using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IUserConsentService.
    /// </summary>
    public class UserConsentService : IUserConsentService
    {
        private readonly IUserConsentRepository _consentRepository;

        public UserConsentService(IUserConsentRepository consentRepository)
        {
            _consentRepository = consentRepository;
        }

        // Lấy lịch sử đồng ý.
        public async Task<List<UserConsent>> GetHistoryAsync(Guid userId)
        {
            List<UserConsent> history = await _consentRepository.GetByUserAsync(userId);
            return history;
        }

        // Kiểm tra đang đồng ý hay không.
        public async Task<bool> HasConsentAsync(Guid userId, byte purpose)
        {
            // Trạng thái hiện tại chính là dòng mới nhất của mục đích này.
            UserConsent? latest = await _consentRepository.GetLatestAsync(userId, purpose);
            if (latest == null)
            {
                return false;   // chưa từng đồng ý
            }

            bool isGranted = latest.IsGranted && latest.WithdrawnAt == null;
            return isGranted;
        }

        // Ghi nhận đồng ý.
        public async Task GrantAsync(Guid userId, byte purpose, string policyVersion, string? ipAddress)
        {
            // Bước 1: mục đích phải từ 1 đến 5; phải biết người dùng đồng ý phiên bản chính sách nào.
            ValidatePurpose(purpose);
            if (string.IsNullOrWhiteSpace(policyVersion))
            {
                throw new ArgumentException("Thiếu phiên bản chính sách.");
            }

            // Bước 2: thêm một dòng "đồng ý". GrantedAt do DB tự gán.
            UserConsent consent = new UserConsent();
            consent.UserId = userId;
            consent.Purpose = purpose;
            consent.PolicyVersion = policyVersion.Trim();
            consent.IsGranted = true;
            consent.IpAddress = ipAddress;

            await _consentRepository.AddAsync(consent);
            await _consentRepository.SaveChangesAsync();
        }

        // Ghi nhận rút đồng ý.
        public async Task WithdrawAsync(Guid userId, byte purpose, string? ipAddress)
        {
            // Bước 1: chỉ rút được khi đang đồng ý.
            ValidatePurpose(purpose);
            UserConsent? latest = await _consentRepository.GetLatestAsync(userId, purpose);
            if (latest == null || !latest.IsGranted || latest.WithdrawnAt != null)
            {
                return;   // vốn chưa đồng ý, không cần ghi gì
            }

            // Bước 2: không sửa dòng cũ; thêm một dòng mới ghi nhận việc rút đồng ý,
            // cùng phiên bản chính sách với lần đồng ý trước đó.
            UserConsent withdrawal = new UserConsent();
            withdrawal.UserId = userId;
            withdrawal.Purpose = purpose;
            withdrawal.PolicyVersion = latest.PolicyVersion;
            withdrawal.IsGranted = false;
            withdrawal.WithdrawnAt = DateTime.UtcNow;
            withdrawal.IpAddress = ipAddress;

            await _consentRepository.AddAsync(withdrawal);
            await _consentRepository.SaveChangesAsync();
        }

        // Hàm phụ: mục đích xử lý dữ liệu phải từ 1 đến 5.
        private static void ValidatePurpose(byte purpose)
        {
            if (purpose < 1 || purpose > 5)
            {
                throw new ArgumentException("Mục đích xử lý dữ liệu không hợp lệ.");
            }
        }
    }
}
