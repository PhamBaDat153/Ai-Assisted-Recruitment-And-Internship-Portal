using Source.Constants;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Suy ra hồ sơ lọc việc làm từ CV mặc định của sinh viên:
    /// - Kỹ năng: kỹ năng trích từ CV mặc định + kỹ năng đã xác nhận trong hồ sơ.
    /// - Tag: tag gắn với CV mặc định.
    /// - Khu vực: tỉnh trong hồ sơ sinh viên.
    /// - Kinh nghiệm: cấp bậc AI đánh giá từ CV (nếu đã phân tích bằng AI), nếu chưa thì tính từ hồ sơ
    ///   (đang học hay đã tốt nghiệp, tổng số tháng làm việc / thực tập).
    /// </summary>
    public class CvMatchProfileService(
        ICVService cvService,
        IStudentProfileService studentProfileService,
        IRecruitmentTagService recruitmentTagService,
        ICvAiAnalysisService cvAiAnalysisService,
        ILocationService locationService) : ICvMatchProfileService
    {
        // Dựng tiêu chí lọc việc từ CV mặc định: kỹ năng, tag, khu vực và mức kinh nghiệm. Chưa có CV mặc định thì trả null.
        public async Task<CvMatchProfile?> BuildAsync(StudentProfile profile)
        {
            CV? defaultCv = await cvService.GetDefaultAsync(profile.Id);
            if (defaultCv == null)
            {
                return null;
            }

            // Kỹ năng và tag.
            List<CVParsedSkill> parsedSkills = await cvService.GetParsedSkillsAsync(defaultCv.Id);
            List<StudentSkill> profileSkills = await studentProfileService.GetSkillsAsync(profile.Id);
            List<RecruitmentTag> cvTags = await recruitmentTagService.GetByCVAsync(defaultCv.Id);
            HashSet<Guid> skillIds = parsedSkills.Select(s => s.SkillId).Concat(profileSkills.Select(s => s.SkillId)).ToHashSet();

            // Khu vực.
            string? provinceName = null;
            if (profile.ProvinceCode.HasValue)
            {
                List<Province> provinces = await locationService.GetProvincesAsync();
                provinceName = provinces.FirstOrDefault(p => p.Code == profile.ProvinceCode.Value)?.Name;
            }

            // Kinh nghiệm: ưu tiên đánh giá của AI trên chính CV mặc định.
            int months = await CountExperienceMonthsAsync(profile.Id);
            byte? aiLevel = null;
            var aiResult = await cvAiAnalysisService.GetLatestAsync(defaultCv.Id);
            if (aiResult is { } latest)
            {
                aiLevel = latest.Analysis.ExperienceLevel switch
                {
                    "student" => JobPostingOptionCodes.ExpStudent,
                    "fresh_graduate" => JobPostingOptionCodes.ExpFreshGraduate,
                    "junior" => JobPostingOptionCodes.ExpJunior,
                    "middle_plus" => JobPostingOptionCodes.ExpMiddlePlus,
                    _ => null
                };
            }
            byte level = aiLevel ?? await EstimateLevelFromProfileAsync(profile.Id, months);

            return new CvMatchProfile
            {
                CvId = defaultCv.Id,
                CvTitle = defaultCv.Title,
                SkillIds = skillIds,
                TagIds = cvTags.Select(t => t.Id).ToHashSet(),
                NeedsAnalysis = defaultCv.ParseStatus == CVParseStatuses.Pending && !string.IsNullOrWhiteSpace(defaultCv.ParsedText),
                ProvinceCode = profile.ProvinceCode,
                ProvinceName = provinceName,
                ExperienceLevel = level,
                ExperienceMonths = months,
                ExperienceFromAi = aiLevel.HasValue,
                MaxExperienceLevel = MaxJobLevelFor(level)
            };
        }

        // Cấp tin tối đa nên ứng tuyển: sinh viên vẫn nộp được tin "Mới tốt nghiệp", còn lại đúng cấp của mình trở xuống.
        private static byte MaxJobLevelFor(byte level) =>
            Math.Max(level, JobPostingOptionCodes.ExpFreshGraduate);

        // Tổng số tháng làm việc / thực tập trong hồ sơ (dự án và hoạt động ngoại khóa không tính).
        private async Task<int> CountExperienceMonthsAsync(Guid studentProfileId)
        {
            DateOnly today = DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));
            List<StudentExperience> experiences = await studentProfileService.GetExperiencesAsync(studentProfileId);
            int months = 0;
            foreach (StudentExperience item in experiences.Where(e => e.ExperienceType is ExperienceTypes.Job or ExperienceTypes.Internship))
            {
                DateOnly end = item.EndDate ?? today;
                int span = (end.Year - item.StartDate.Year) * 12 + end.Month - item.StartDate.Month;
                months += Math.Max(0, span);
            }
            return months;
        }

        // Ước lượng cấp kinh nghiệm từ hồ sơ khi CV chưa được AI đánh giá.
        private async Task<byte> EstimateLevelFromProfileAsync(Guid studentProfileId, int months)
        {
            if (months >= 36)
            {
                return JobPostingOptionCodes.ExpMiddlePlus;
            }
            if (months >= 12)
            {
                return JobPostingOptionCodes.ExpJunior;
            }

            // Còn học nếu có bậc học chưa tới năm tốt nghiệp dự kiến (hoặc chưa khai năm tốt nghiệp).
            int currentYear = VietnamTime.FromUtc(DateTime.UtcNow).Year;
            List<StudentEducation> educations = await studentProfileService.GetEducationsAsync(studentProfileId);
            bool isStudying = educations.Count == 0
                || educations.Any(e => e.ExpectedGraduationYear == null || e.ExpectedGraduationYear >= currentYear);
            return isStudying ? JobPostingOptionCodes.ExpStudent : JobPostingOptionCodes.ExpFreshGraduate;
        }
    }
}
