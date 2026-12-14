using Source.Models.Entities;

namespace Source.Services.Interfaces
{
    /// <summary>
    /// Nghiệp vụ hồ sơ sinh viên: thông tin cá nhân, quyền riêng tư,
    /// quá trình học tập, kinh nghiệm và kỹ năng tự khai.
    ///
    /// Tham số "studentProfileId" luôn là hồ sơ của người đang đăng nhập (controller lấy từ tài khoản),
    /// service dùng nó để kiểm tra sinh viên chỉ sửa được dữ liệu của chính mình.
    /// </summary>
    public interface IStudentProfileService
    {
        // ----- Hồ sơ -----

        // Lấy hồ sơ theo tài khoản đăng nhập. Trả về null nếu chưa tạo.
        Task<StudentProfile?> GetByUserIdAsync(Guid userId);

        // Lấy hồ sơ đầy đủ (học vấn, kinh nghiệm, kỹ năng). Trả về null nếu không có.
        Task<StudentProfile?> GetDetailAsync(Guid studentProfileId);

        // Tạo hồ sơ cho tài khoản sinh viên (mỗi tài khoản một hồ sơ).
        Task<StudentProfile> CreateAsync(Guid userId, string fullName);

        // Cập nhật thông tin cá nhân.
        Task UpdateAsync(Guid studentProfileId, StudentProfile profileData);

        // Đổi (hoặc xóa khi avatarUrl = null) ảnh đại diện. Trả về đường dẫn ảnh cũ để controller dọn tệp trên Cloudinary.
        Task<string?> UpdateAvatarAsync(Guid studentProfileId, string? avatarUrl);

        // Đổi (hoặc xóa khi coverUrl = null) ảnh bìa. Trả về đường dẫn ảnh cũ.
        Task<string?> UpdateCoverAsync(Guid studentProfileId, string? coverUrl);

        // Cập nhật các cài đặt quyền riêng tư.
        Task UpdatePrivacyAsync(Guid studentProfileId, bool isOpenToWork, bool showPhoneToEmployers, bool showEmailToEmployers, bool allowAIProcessing);

        // Xóa mềm hồ sơ.
        Task DeleteAsync(Guid studentProfileId);

        // ----- Học vấn -----

        // Lấy quá trình học tập.
        Task<List<StudentEducation>> GetEducationsAsync(Guid studentProfileId);

        // Thêm một dòng học vấn.
        Task<StudentEducation> AddEducationAsync(Guid studentProfileId, StudentEducation educationData);

        // Sửa một dòng học vấn.
        Task UpdateEducationAsync(Guid studentProfileId, Guid educationId, StudentEducation educationData);

        // Xóa một dòng học vấn.
        Task DeleteEducationAsync(Guid studentProfileId, Guid educationId);

        // ----- Kinh nghiệm -----

        // Lấy danh sách kinh nghiệm.
        Task<List<StudentExperience>> GetExperiencesAsync(Guid studentProfileId);

        // Thêm một kinh nghiệm.
        Task<StudentExperience> AddExperienceAsync(Guid studentProfileId, StudentExperience experienceData);

        // Sửa một kinh nghiệm.
        Task UpdateExperienceAsync(Guid studentProfileId, Guid experienceId, StudentExperience experienceData);

        // Xóa một kinh nghiệm.
        Task DeleteExperienceAsync(Guid studentProfileId, Guid experienceId);

        // ----- Kỹ năng -----

        // Lấy danh sách kỹ năng tự khai.
        Task<List<StudentSkill>> GetSkillsAsync(Guid studentProfileId);

        // Thêm hoặc sửa một kỹ năng (mức thành thạo 1-5, số năm kinh nghiệm).
        Task SetSkillAsync(Guid studentProfileId, Guid skillId, byte proficiencyLevel, decimal? yearsOfExperience);

        // Bỏ một kỹ năng.
        Task RemoveSkillAsync(Guid studentProfileId, Guid skillId);
    }
}
