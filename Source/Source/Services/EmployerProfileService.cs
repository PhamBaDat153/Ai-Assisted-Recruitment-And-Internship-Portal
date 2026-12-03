using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IEmployerProfileService.
    /// </summary>
    public class EmployerProfileService : IEmployerProfileService
    {
        private readonly IEmployerProfileRepository _employerProfileRepository;

        public EmployerProfileService(IEmployerProfileRepository employerProfileRepository)
        {
            _employerProfileRepository = employerProfileRepository;
        }

        // Lấy hồ sơ theo tài khoản.
        public async Task<EmployerProfile?> GetByUserIdAsync(Guid userId)
        {
            EmployerProfile? profile = await _employerProfileRepository.GetByUserIdAsync(userId);
            return profile;
        }

        // Lấy hồ sơ theo Id.
        public async Task<EmployerProfile?> GetByIdAsync(Guid id)
        {
            EmployerProfile? profile = await _employerProfileRepository.GetByIdAsync(id);
            return profile;
        }

        // Tạo hồ sơ.
        public async Task<EmployerProfile> CreateAsync(Guid userId, string fullName, string? jobTitle, string? phoneNumber)
        {
            // Bước 1: mỗi tài khoản chỉ có một hồ sơ nhà tuyển dụng (UserId là UNIQUE).
            EmployerProfile? existingProfile = await _employerProfileRepository.GetByUserIdAsync(userId);
            if (existingProfile != null)
            {
                throw new InvalidOperationException("Tài khoản này đã có hồ sơ nhà tuyển dụng.");
            }

            // Bước 2: kiểm tra số điện thoại đúng định dạng DB yêu cầu.
            string? normalizedPhone = PhoneNumberHelper.NormalizeOptional(phoneNumber);

            // Bước 3: tạo và lưu hồ sơ.
            EmployerProfile newProfile = new EmployerProfile();
            newProfile.UserId = userId;
            newProfile.FullName = fullName.Trim();
            newProfile.JobTitle = TextHelper.TrimOrNull(jobTitle);
            newProfile.PhoneNumber = normalizedPhone;

            await _employerProfileRepository.AddAsync(newProfile);
            await _employerProfileRepository.SaveChangesAsync();
            return newProfile;
        }

        // Cập nhật hồ sơ.
        public async Task UpdateAsync(Guid id, string fullName, string? jobTitle, string? phoneNumber, string? avatarUrl)
        {
            // Bước 1: tìm hồ sơ.
            EmployerProfile? profile = await _employerProfileRepository.GetByIdAsync(id);
            if (profile == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ nhà tuyển dụng.");
            }

            // Bước 2: gán giá trị mới và thời điểm cập nhật.
            profile.FullName = fullName.Trim();
            profile.JobTitle = TextHelper.TrimOrNull(jobTitle);
            profile.PhoneNumber = PhoneNumberHelper.NormalizeOptional(phoneNumber);
            profile.AvatarUrl = TextHelper.TrimOrNull(avatarUrl);
            profile.UpdatedAt = DateTime.UtcNow;

            // Bước 3: lưu.
            await _employerProfileRepository.SaveChangesAsync();
        }

        // Xóa mềm hồ sơ.
        public async Task DeleteAsync(Guid id)
        {
            EmployerProfile? profile = await _employerProfileRepository.GetByIdAsync(id);
            if (profile == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ nhà tuyển dụng.");
            }

            // Xóa mềm = chỉ ghi thời điểm xóa, không xóa dòng khỏi DB.
            profile.DeletedAt = DateTime.UtcNow;
            await _employerProfileRepository.SaveChangesAsync();
        }
    }
}
