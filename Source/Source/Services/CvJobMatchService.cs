using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Source.Constants;
using Source.Models.AI;
using Source.Models.Entities;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ICvJobMatchService.
    /// </summary>
    public partial class CvJobMatchService(
        ICVService cvService,
        IJobPostingService jobPostingService,
        IStudentProfileService studentProfileService,
        IMatchingResultService matchingResultService,
        IAISuggestionService aiSuggestionService,
        ICvJobMatcher matcher) : ICvJobMatchService
    {
        private const int ExplanationMaxLength = 2000;   // cột MatchingResults.Explanation

        private static readonly JsonSerializerOptions StorageJsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        // Tính điều kiện nộp theo điểm AI cho từng CV của sinh viên với một tin.
        public async Task<Dictionary<Guid, CvApplyGate>> GetApplyGatesAsync(JobPosting posting, IEnumerable<CV> cvs)
        {
            Dictionary<Guid, CvApplyGate> gates = new Dictionary<Guid, CvApplyGate>();
            foreach (CV cv in cvs)
            {
                MatchingResult? latest = posting.MinAiMatchScore.HasValue
                    ? await matchingResultService.GetLatestAsync(cv.Id, posting.Id)
                    : null;
                gates[cv.Id] = CvJobMatchRules.Evaluate(posting, cv, latest);
            }
            return gates;
        }

        // Lấy điểm gần nhất của cặp CV - tin kèm nhận xét của AI; không đọc được nhận xét thì chỉ dựng phần điểm.
        public async Task<CvJobMatchSnapshot?> GetLatestAsync(Guid cvId, Guid jobPostingId)
        {
            MatchingResult? result = await matchingResultService.GetLatestAsync(cvId, jobPostingId);
            if (result == null)
            {
                return null;
            }

            AISuggestion? record = await aiSuggestionService.GetLatestForCVAndJobAsync(cvId, jobPostingId);
            CvJobMatchResult? detail = null;
            if (record != null)
            {
                try
                {
                    detail = JsonSerializer.Deserialize<CvJobMatchResult>(record.SuggestionText);
                }
                catch (JsonException)
                {
                    detail = null;
                }
            }

            // Không có nhận xét chi tiết (ví dụ kết quả do hệ thống khác tính): chỉ hiện điểm và phần giải thích ngắn.
            detail ??= new CvJobMatchResult
            {
                Score = (int)Math.Round(result.Score),
                SkillScore = (int)Math.Round(result.SkillScore ?? 0),
                ExperienceScore = (int)Math.Round(result.ExperienceScore ?? 0),
                EducationScore = (int)Math.Round(result.EducationScore ?? 0),
                Summary = result.Explanation ?? string.Empty
            };
            return new CvJobMatchSnapshot(result, detail);
        }

        // Nhờ AI so sánh CV với tin: kiểm tra quyền -> chuẩn bị dữ liệu -> gọi AI -> khớp kỹ năng -> lưu điểm và nhận xét.
        public async Task<CvJobMatchSnapshot> AnalyzeAsync(StudentProfile profile, Guid cvId, Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            // Bước 1: kiểm tra TRƯỚC khi gửi dữ liệu ra ngoài: sinh viên phải cho phép AI xử lý hồ sơ.
            if (!profile.AllowAIProcessing)
            {
                throw new InvalidOperationException("Bạn chưa cho phép AI xử lý hồ sơ. Hãy bật tùy chọn này ở mục Quyền riêng tư.");
            }

            CV cv = await cvService.GetForStudentAsync(profile.Id, cvId)
                ?? throw new KeyNotFoundException("Không tìm thấy CV.");
            if (string.IsNullOrWhiteSpace(cv.ParsedText))
            {
                throw new InvalidOperationException("Không đọc được chữ trong CV này (có thể là ảnh scan). Hãy chọn CV khác hoặc thay bằng bản PDF.");
            }

            JobPosting posting = await jobPostingService.GetDetailAsync(jobPostingId)
                ?? throw new KeyNotFoundException("Không tìm thấy tin tuyển dụng.");
            if (posting.Status is not (JobPostingStatuses.Published or JobPostingStatuses.Closed or JobPostingStatuses.Expired))
            {
                throw new KeyNotFoundException("Không tìm thấy tin tuyển dụng.");
            }

            // Bước 2: chuẩn bị dữ liệu cho AI (nội dung tin bằng tiếng Việt, đã bỏ thẻ HTML).
            List<StudentSkill> profileSkills = await studentProfileService.GetSkillsAsync(profile.Id);
            ResolvedJobPostingContent content = JobPostingLocalizationHelper.ResolveContent(posting, LanguageCodes.Vietnamese);
            List<JobPostingSkill> jobSkills = posting.JobPostingSkills
                .Where(js => js.Skill != null && js.Skill.IsActive)
                .OrderByDescending(js => js.IsRequired)
                .ThenBy(js => js.Skill.Name)
                .ToList();

            var input = new CvJobMatchInput
            {
                CvText = cv.ParsedText,
                ProfileSkills = profileSkills
                    .Where(s => s.Skill != null)
                    .Select(s => $"{s.Skill.Name} (mức {s.ProficiencyLevel}/5)")
                    .ToList(),
                JobTitle = content.Title,
                CompanyName = posting.Company?.NameVi ?? string.Empty,
                JobType = JobPostingLocalizationHelper.GetJobTypeLabel(posting.JobType),
                WorkMode = JobPostingLocalizationHelper.GetWorkModeLabel(posting.WorkMode),
                ExperienceLevel = JobPostingLocalizationHelper.GetExperienceLevelLabel(posting.ExperienceLevel),
                Location = posting.ProvinceCodeNavigation?.Name ?? string.Empty,
                Description = ToPlainText(content.Description),
                Requirements = ToPlainText(content.Requirements),
                Benefits = string.IsNullOrWhiteSpace(content.Benefits) ? null : ToPlainText(content.Benefits),
                JobSkills = jobSkills
                    .Select(js => js.Skill.Name + " (" + (js.IsRequired ? "bắt buộc" : "ưu tiên")
                        + (js.MinProficiencyLevel.HasValue ? $", tối thiểu mức {js.MinProficiencyLevel}/5" : "") + ")")
                    .ToList()
            };

            // Bước 3: gọi AI.
            CvJobMatchResult detail = await matcher.MatchAsync(input, cancellationToken);

            // Bước 4: đổi tên kỹ năng khớp / thiếu thành SkillId của tin (bỏ tên không thuộc danh sách kỹ năng của tin).
            Dictionary<string, JobPostingSkill> jobSkillByName = jobSkills
                .GroupBy(js => js.Skill.Name.Trim().ToUpperInvariant())
                .ToDictionary(group => group.Key, group => group.First());
            List<MatchingResultSkill> skillDetails = new List<MatchingResultSkill>();
            detail.MatchedSkills = MapSkills(detail.MatchedSkills, SkillMatchTypes.Matched, jobSkillByName, skillDetails);
            detail.MissingSkills = MapSkills(detail.MissingSkills, SkillMatchTypes.Missing, jobSkillByName, skillDetails);

            // Bước 5: lưu điểm (MatchingResults) và nhận xét đầy đủ (AISuggestions).
            string explanation = detail.Summary.Trim();
            if (explanation.Length > ExplanationMaxLength)
            {
                explanation = explanation[..ExplanationMaxLength];
            }
            MatchingResult saved = await matchingResultService.SaveResultAsync(new MatchingResult
            {
                CVId = cv.Id,
                JobPostingId = posting.Id,
                Score = detail.Score,
                SkillScore = detail.SkillScore,
                ExperienceScore = detail.ExperienceScore,
                EducationScore = detail.EducationScore,
                ModelVersion = matcher.ModelVersion,
                Trigger = MatchingTriggers.Manual,
                Explanation = explanation
            }, skillDetails);

            await aiSuggestionService.CreateAsync(new AISuggestion
            {
                StudentProfileId = profile.Id,
                CVId = cv.Id,
                JobPostingId = posting.Id,
                TargetType = AISuggestionTargets.CV,
                SuggestionText = JsonSerializer.Serialize(detail, StorageJsonOptions),
                ModelVersion = matcher.ModelVersion
            });

            // ComputedAt do DB gán; nếu EF chưa đọc lại thì dùng giờ hiện tại để hiển thị.
            if (saved.ComputedAt == default)
            {
                saved.ComputedAt = DateTime.UtcNow;
            }
            return new CvJobMatchSnapshot(saved, detail);
        }

        // Giữ lại tên kỹ năng thuộc tin (đúng tên trong danh mục), thêm dòng giải thích cho từng kỹ năng.
        private static List<string> MapSkills(
            List<string> names, byte matchType, Dictionary<string, JobPostingSkill> jobSkillByName, List<MatchingResultSkill> skillDetails)
        {
            List<string> kept = new List<string>();
            foreach (string name in names)
            {
                if (!jobSkillByName.TryGetValue((name ?? string.Empty).Trim().ToUpperInvariant(), out JobPostingSkill? jobSkill)
                    || skillDetails.Any(d => d.SkillId == jobSkill.SkillId))
                {
                    continue;
                }

                skillDetails.Add(new MatchingResultSkill
                {
                    SkillId = jobSkill.SkillId,
                    MatchType = matchType,
                    Weight = jobSkill.IsRequired ? 1m : 0.5m
                });
                kept.Add(jobSkill.Skill.Name);
            }
            return kept;
        }

        // Bỏ thẻ HTML của trình soạn thảo, giữ xuống dòng giữa các đoạn / mục danh sách.
        private static string ToPlainText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }
            string text = BlockTagPattern().Replace(html, "\n");
            text = AnyTagPattern().Replace(text, string.Empty);
            text = WebUtility.HtmlDecode(text);
            return ExtraBlankLinesPattern().Replace(text, "\n\n").Trim();
        }

        // Biểu thức tìm các thẻ HTML xuống dòng (br, đóng p, li, tiêu đề).
        [GeneratedRegex(@"<\s*(br|/p|/li|/h[1-6]|/blockquote)\s*/?\s*>", RegexOptions.IgnoreCase)]
        private static partial Regex BlockTagPattern();

        // Biểu thức tìm mọi thẻ HTML để bỏ đi.
        [GeneratedRegex("<[^>]+>")]
        private static partial Regex AnyTagPattern();

        // Biểu thức tìm nhiều dòng trống liền nhau để gộp lại.
        [GeneratedRegex(@"\n\s*\n\s*\n+")]
        private static partial Regex ExtraBlankLinesPattern();
    }
}
