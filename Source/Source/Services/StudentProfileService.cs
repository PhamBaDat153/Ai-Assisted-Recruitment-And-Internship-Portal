using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IStudentProfileService.
    /// </summary>
    public class StudentProfileService : IStudentProfileService
    {
        private readonly IStudentProfileRepository _profileRepository;
        private readonly IStudentEducationRepository _educationRepository;
        private readonly IStudentExperienceRepository _experienceRepository;
        private readonly IStudentSkillRepository _studentSkillRepository;
        private readonly ISkillRepository _skillRepository;

        public StudentProfileService(
            IStudentProfileRepository profileRepository,
            IStudentEducationRepository educationRepository,
            IStudentExperienceRepository experienceRepository,
            IStudentSkillRepository studentSkillRepository,
            ISkillRepository skillRepository)
        {
            _profileRepository = profileRepository;
            _educationRepository = educationRepository;
            _experienceRepository = experienceRepository;
            _studentSkillRepository = studentSkillRepository;
            _skillRepository = skillRepository;
        }

        // =============================== Hồ sơ ===============================

        // Lấy hồ sơ theo tài khoản.
        public async Task<StudentProfile?> GetByUserIdAsync(Guid userId)
        {
            StudentProfile? profile = await _profileRepository.GetByUserIdAsync(userId);
            return profile;
        }

        // Lấy hồ sơ đầy đủ.
        public async Task<StudentProfile?> GetDetailAsync(Guid studentProfileId)
        {
            StudentProfile? profile = await _profileRepository.GetDetailAsync(studentProfileId);
            return profile;
        }

        // Tạo hồ sơ.
        public async Task<StudentProfile> CreateAsync(Guid userId, string fullName)
        {
            // Bước 1: mỗi tài khoản chỉ có một hồ sơ sinh viên (UserId là UNIQUE).
            StudentProfile? existingProfile = await _profileRepository.GetByUserIdAsync(userId);
            if (existingProfile != null)
            {
                throw new InvalidOperationException("Tài khoản này đã có hồ sơ sinh viên.");
            }
            if (string.IsNullOrWhiteSpace(fullName))
            {
                throw new ArgumentException("Họ tên không được để trống.");
            }

            // Bước 2: tạo hồ sơ. Hai cờ dưới đây phải gán rõ ràng (xem Data/AppDbContext.Defaults.cs).
            StudentProfile newProfile = new StudentProfile();
            newProfile.UserId = userId;
            newProfile.FullName = fullName.Trim();
            newProfile.IsOpenToWork = true;
            newProfile.AllowAIProcessing = true;

            // Bước 3: lưu.
            await _profileRepository.AddAsync(newProfile);
            await _profileRepository.SaveChangesAsync();
            return newProfile;
        }

        // Cập nhật thông tin cá nhân.
        public async Task UpdateAsync(Guid studentProfileId, StudentProfile profileData)
        {
            // Bước 1: tìm hồ sơ.
            StudentProfile profile = await GetProfileOrThrowAsync(studentProfileId);

            // Bước 2: kiểm tra dữ liệu theo ràng buộc của DB.
            if (string.IsNullOrWhiteSpace(profileData.FullName))
            {
                throw new ArgumentException("Họ tên không được để trống.");
            }
            if (profileData.Gender != null && (profileData.Gender < 1 || profileData.Gender > 3))
            {
                throw new ArgumentException("Giới tính không hợp lệ.");
            }

            // Bước 3: chép dữ liệu mới.
            profile.FullName = profileData.FullName.Trim();
            profile.FamilyName = TextHelper.TrimOrNull(profileData.FamilyName);
            profile.GivenName = TextHelper.TrimOrNull(profileData.GivenName);
            profile.DateOfBirth = profileData.DateOfBirth;
            profile.Gender = profileData.Gender;
            profile.PhoneNumber = PhoneNumberHelper.NormalizeOptional(profileData.PhoneNumber);
            profile.ProvinceCode = profileData.ProvinceCode;
            profile.WardCode = profileData.WardCode;
            profile.StreetAddress = TextHelper.TrimOrNull(profileData.StreetAddress);
            profile.Headline = TextHelper.TrimOrNull(profileData.Headline);
            profile.Summary = TextHelper.TrimOrNull(profileData.Summary);
            profile.AvatarUrl = TextHelper.TrimOrNull(profileData.AvatarUrl);
            profile.UpdatedAt = DateTime.UtcNow;

            // Bước 4: lưu.
            await _profileRepository.SaveChangesAsync();
        }

        // Cập nhật quyền riêng tư.
        public async Task UpdatePrivacyAsync(Guid studentProfileId, bool isOpenToWork, bool showPhoneToEmployers, bool showEmailToEmployers, bool allowAIProcessing)
        {
            StudentProfile profile = await GetProfileOrThrowAsync(studentProfileId);

            profile.IsOpenToWork = isOpenToWork;
            profile.ShowPhoneToEmployers = showPhoneToEmployers;
            profile.ShowEmailToEmployers = showEmailToEmployers;
            profile.AllowAIProcessing = allowAIProcessing;
            profile.UpdatedAt = DateTime.UtcNow;

            await _profileRepository.SaveChangesAsync();
        }

        // Xóa mềm hồ sơ.
        public async Task DeleteAsync(Guid studentProfileId)
        {
            StudentProfile profile = await GetProfileOrThrowAsync(studentProfileId);
            profile.DeletedAt = DateTime.UtcNow;
            await _profileRepository.SaveChangesAsync();
        }

        // =============================== Học vấn ===============================

        // Lấy quá trình học tập.
        public async Task<List<StudentEducation>> GetEducationsAsync(Guid studentProfileId)
        {
            List<StudentEducation> educations = await _educationRepository.GetByStudentAsync(studentProfileId);
            return educations;
        }

        // Thêm học vấn.
        public async Task<StudentEducation> AddEducationAsync(Guid studentProfileId, StudentEducation educationData)
        {
            // Bước 1: hồ sơ phải tồn tại; dữ liệu phải hợp lệ.
            await GetProfileOrThrowAsync(studentProfileId);
            ValidateEducation(educationData);

            // Bước 2: tạo dòng mới gắn với hồ sơ của người đang đăng nhập.
            StudentEducation newEducation = new StudentEducation();
            newEducation.StudentProfileId = studentProfileId;
            CopyEducation(educationData, newEducation);

            // Bước 3: lưu.
            await _educationRepository.AddAsync(newEducation);
            await _educationRepository.SaveChangesAsync();
            return newEducation;
        }

        // Sửa học vấn.
        public async Task UpdateEducationAsync(Guid studentProfileId, Guid educationId, StudentEducation educationData)
        {
            // Bước 1: tìm dòng học vấn và kiểm tra nó thuộc về sinh viên này.
            StudentEducation education = await GetOwnedEducationAsync(studentProfileId, educationId);

            // Bước 2: kiểm tra và chép dữ liệu mới.
            ValidateEducation(educationData);
            CopyEducation(educationData, education);
            education.UpdatedAt = DateTime.UtcNow;

            // Bước 3: lưu.
            await _educationRepository.SaveChangesAsync();
        }

        // Xóa học vấn.
        public async Task DeleteEducationAsync(Guid studentProfileId, Guid educationId)
        {
            StudentEducation education = await GetOwnedEducationAsync(studentProfileId, educationId);
            _educationRepository.Remove(education);
            await _educationRepository.SaveChangesAsync();
        }

        // =============================== Kinh nghiệm ===============================

        // Lấy danh sách kinh nghiệm.
        public async Task<List<StudentExperience>> GetExperiencesAsync(Guid studentProfileId)
        {
            List<StudentExperience> experiences = await _experienceRepository.GetByStudentAsync(studentProfileId);
            return experiences;
        }

        // Thêm kinh nghiệm.
        public async Task<StudentExperience> AddExperienceAsync(Guid studentProfileId, StudentExperience experienceData)
        {
            await GetProfileOrThrowAsync(studentProfileId);
            ValidateExperience(experienceData);

            StudentExperience newExperience = new StudentExperience();
            newExperience.StudentProfileId = studentProfileId;
            CopyExperience(experienceData, newExperience);

            await _experienceRepository.AddAsync(newExperience);
            await _experienceRepository.SaveChangesAsync();
            return newExperience;
        }

        // Sửa kinh nghiệm.
        public async Task UpdateExperienceAsync(Guid studentProfileId, Guid experienceId, StudentExperience experienceData)
        {
            StudentExperience experience = await GetOwnedExperienceAsync(studentProfileId, experienceId);

            ValidateExperience(experienceData);
            CopyExperience(experienceData, experience);
            experience.UpdatedAt = DateTime.UtcNow;

            await _experienceRepository.SaveChangesAsync();
        }

        // Xóa kinh nghiệm.
        public async Task DeleteExperienceAsync(Guid studentProfileId, Guid experienceId)
        {
            StudentExperience experience = await GetOwnedExperienceAsync(studentProfileId, experienceId);
            _experienceRepository.Remove(experience);
            await _experienceRepository.SaveChangesAsync();
        }

        // =============================== Kỹ năng ===============================

        // Lấy danh sách kỹ năng.
        public async Task<List<StudentSkill>> GetSkillsAsync(Guid studentProfileId)
        {
            List<StudentSkill> skills = await _studentSkillRepository.GetByStudentAsync(studentProfileId);
            return skills;
        }

        // Thêm hoặc sửa kỹ năng.
        public async Task SetSkillAsync(Guid studentProfileId, Guid skillId, byte proficiencyLevel, decimal? yearsOfExperience)
        {
            // Bước 1: kiểm tra dữ liệu theo ràng buộc của DB.
            if (proficiencyLevel < 1 || proficiencyLevel > 5)
            {
                throw new ArgumentException("Mức thành thạo phải từ 1 đến 5.");
            }
            if (yearsOfExperience != null && yearsOfExperience < 0)
            {
                throw new ArgumentException("Số năm kinh nghiệm không được âm.");
            }

            // Bước 2: hồ sơ và kỹ năng phải tồn tại.
            await GetProfileOrThrowAsync(studentProfileId);
            Skill? skill = await _skillRepository.GetByIdAsync(skillId);
            if (skill == null || !skill.IsActive)
            {
                throw new KeyNotFoundException("Không tìm thấy kỹ năng.");
            }

            // Bước 3: đã có thì sửa, chưa có thì thêm.
            StudentSkill? existing = await _studentSkillRepository.GetAsync(studentProfileId, skillId);
            if (existing != null)
            {
                existing.ProficiencyLevel = proficiencyLevel;
                existing.YearsOfExperience = yearsOfExperience;
            }
            else
            {
                StudentSkill newStudentSkill = new StudentSkill();
                newStudentSkill.StudentProfileId = studentProfileId;
                newStudentSkill.SkillId = skillId;
                newStudentSkill.ProficiencyLevel = proficiencyLevel;
                newStudentSkill.YearsOfExperience = yearsOfExperience;
                await _studentSkillRepository.AddAsync(newStudentSkill);
            }

            // Bước 4: lưu.
            await _studentSkillRepository.SaveChangesAsync();
        }

        // Bỏ kỹ năng.
        public async Task RemoveSkillAsync(Guid studentProfileId, Guid skillId)
        {
            StudentSkill? studentSkill = await _studentSkillRepository.GetAsync(studentProfileId, skillId);
            if (studentSkill == null)
            {
                return;   // không có thì coi như đã bỏ
            }

            _studentSkillRepository.Remove(studentSkill);
            await _studentSkillRepository.SaveChangesAsync();
        }

        // =============================== Hàm phụ ===============================

        // Tìm hồ sơ; báo lỗi nếu không có.
        private async Task<StudentProfile> GetProfileOrThrowAsync(Guid studentProfileId)
        {
            StudentProfile? profile = await _profileRepository.GetByIdAsync(studentProfileId);
            if (profile == null)
            {
                throw new KeyNotFoundException("Không tìm thấy hồ sơ sinh viên.");
            }
            return profile;
        }

        // Tìm dòng học vấn và kiểm tra nó thuộc về sinh viên; báo lỗi nếu không.
        private async Task<StudentEducation> GetOwnedEducationAsync(Guid studentProfileId, Guid educationId)
        {
            StudentEducation? education = await _educationRepository.GetByIdAsync(educationId);
            if (education == null || education.StudentProfileId != studentProfileId)
            {
                throw new KeyNotFoundException("Không tìm thấy thông tin học vấn.");
            }
            return education;
        }

        // Tìm dòng kinh nghiệm và kiểm tra nó thuộc về sinh viên; báo lỗi nếu không.
        private async Task<StudentExperience> GetOwnedExperienceAsync(Guid studentProfileId, Guid experienceId)
        {
            StudentExperience? experience = await _experienceRepository.GetByIdAsync(experienceId);
            if (experience == null || experience.StudentProfileId != studentProfileId)
            {
                throw new KeyNotFoundException("Không tìm thấy thông tin kinh nghiệm.");
            }
            return experience;
        }

        // Kiểm tra học vấn theo các ràng buộc CHECK trong DB.
        private static void ValidateEducation(StudentEducation data)
        {
            if (data.Degree < 1 || data.Degree > 4)
            {
                throw new ArgumentException("Bậc học không hợp lệ.");
            }
            if (data.ExpectedGraduationYear != null && data.ExpectedGraduationYear < data.StartYear)
            {
                throw new ArgumentException("Năm tốt nghiệp phải sau năm bắt đầu.");
            }
            if (data.GPAScale != null && data.GPAScale != 4 && data.GPAScale != 10)
            {
                throw new ArgumentException("Thang điểm GPA chỉ có thể là 4 hoặc 10.");
            }
            if (data.GPA != null)
            {
                // Có GPA thì phải có thang điểm, và GPA nằm trong khoảng 0 đến thang điểm.
                if (data.GPAScale == null)
                {
                    throw new ArgumentException("Vui lòng chọn thang điểm GPA.");
                }
                if (data.GPA < 0 || data.GPA > data.GPAScale)
                {
                    throw new ArgumentException("GPA không hợp lệ so với thang điểm.");
                }
            }
        }

        // Chép dữ liệu học vấn.
        private static void CopyEducation(StudentEducation source, StudentEducation target)
        {
            target.UniversityId = source.UniversityId;
            target.MajorId = source.MajorId;
            target.Degree = source.Degree;
            target.StartYear = source.StartYear;
            target.ExpectedGraduationYear = source.ExpectedGraduationYear;
            target.GPA = source.GPA;
            target.GPAScale = source.GPAScale;
            target.Description = TextHelper.TrimOrNull(source.Description);
        }

        // Kiểm tra kinh nghiệm theo các ràng buộc CHECK trong DB.
        private static void ValidateExperience(StudentExperience data)
        {
            if (data.ExperienceType < 1 || data.ExperienceType > 4)
            {
                throw new ArgumentException("Loại kinh nghiệm không hợp lệ.");
            }
            if (string.IsNullOrWhiteSpace(data.Title))
            {
                throw new ArgumentException("Tiêu đề không được để trống.");
            }
            if (data.EndDate != null && data.EndDate < data.StartDate)
            {
                throw new ArgumentException("Ngày kết thúc phải sau ngày bắt đầu.");
            }
        }

        // Chép dữ liệu kinh nghiệm.
        private static void CopyExperience(StudentExperience source, StudentExperience target)
        {
            target.ExperienceType = source.ExperienceType;
            target.Title = source.Title.Trim();
            target.Organization = TextHelper.TrimOrNull(source.Organization);
            target.StartDate = source.StartDate;
            target.EndDate = source.EndDate;
            target.Description = TextHelper.TrimOrNull(source.Description);
        }
    }
}
