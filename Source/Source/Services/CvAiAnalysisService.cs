using System.Text.Encodings.Web;
using System.Text.Json;
using Source.Constants;
using Source.Models.AI;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ICvAiAnalysisService.
    /// </summary>
    public class CvAiAnalysisService(
        ICVService cvService,
        IAISuggestionService aiSuggestionService,
        ISkillRepository skillRepository,
        ICvAiAnalyzer analyzer) : ICvAiAnalysisService
    {
        // Giữ nguyên tiếng Việt khi lưu JSON (không đổi thành \u1EA1...).
        private static readonly JsonSerializerOptions StorageJsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private const int EvidenceMaxLength = 500;   // cột CVParsedSkills.EvidenceText

        // Phân tích CV bằng AI: kiểm tra quyền -> gọi AI -> khớp kỹ năng với danh mục -> lưu kết quả.
        public async Task<(CvAiAnalysis Analysis, int MatchedSkillCount)> AnalyzeAsync(
            StudentProfile profile, Guid cvId, CancellationToken cancellationToken = default)
        {
            // Bước 1: kiểm tra TRƯỚC khi gửi dữ liệu ra ngoài: sinh viên phải cho phép AI xử lý hồ sơ.
            if (!profile.AllowAIProcessing)
            {
                throw new InvalidOperationException("Bạn chưa cho phép AI xử lý hồ sơ. Hãy bật tùy chọn này ở mục Quyền riêng tư.");
            }

            CV? cv = await cvService.GetForStudentAsync(profile.Id, cvId);
            if (cv == null)
            {
                throw new KeyNotFoundException("Không tìm thấy CV.");
            }
            if (string.IsNullOrWhiteSpace(cv.ParsedText))
            {
                throw new InvalidOperationException("Không đọc được chữ trong CV này (có thể là ảnh scan). Hãy tải bản PDF xuất từ Word/Canva.");
            }

            // Bước 2: gửi nội dung CV kèm danh mục kỹ năng cho AI.
            List<Skill> skills = await skillRepository.GetActiveAsync();
            List<string> catalog = skills.Select(skill => skill.Name).OrderBy(name => name).ToList();
            CvAiAnalysis analysis = await analyzer.AnalyzeAsync(cv.ParsedText, catalog, cancellationToken);

            // Bước 3: đổi tên kỹ năng AI trả về thành SkillId. Tên không có trong danh mục chuyển sang "kỹ năng khác".
            Dictionary<string, Skill> skillByName = skills
                .GroupBy(skill => skill.NormalizedName)
                .ToDictionary(group => group.Key, group => group.First());
            Dictionary<Guid, CVParsedSkill> parsedBySkill = new Dictionary<Guid, CVParsedSkill>();
            List<CvAiSkill> catalogSkills = new List<CvAiSkill>();

            foreach (CvAiSkill aiSkill in analysis.Skills)
            {
                string key = (aiSkill.Name ?? string.Empty).Trim().ToUpperInvariant();
                if (!skillByName.TryGetValue(key, out Skill? skill))
                {
                    if (!string.IsNullOrWhiteSpace(aiSkill.Name) && !analysis.OtherSkills.Contains(aiSkill.Name.Trim()))
                    {
                        analysis.OtherSkills.Add(aiSkill.Name.Trim());
                    }
                    continue;
                }

                decimal confidence = Math.Round((decimal)Math.Clamp(aiSkill.Confidence, 0, 1), 4);
                if (parsedBySkill.TryGetValue(skill.Id, out CVParsedSkill? existing) && existing.Confidence >= confidence)
                {
                    continue;
                }

                string? evidence = string.IsNullOrWhiteSpace(aiSkill.Evidence) ? null : aiSkill.Evidence.Trim();
                if (evidence != null && evidence.Length > EvidenceMaxLength)
                {
                    evidence = evidence[..EvidenceMaxLength];
                }

                parsedBySkill[skill.Id] = new CVParsedSkill { SkillId = skill.Id, Confidence = confidence, EvidenceText = evidence };
                aiSkill.Name = skill.Name;   // chuẩn hóa về đúng tên trong danh mục để hiển thị
                catalogSkills.Add(aiSkill);
            }
            analysis.Skills = catalogSkills
                .GroupBy(item => item.Name)
                .Select(group => group.OrderByDescending(item => item.Confidence).First())
                .OrderByDescending(item => item.Confidence)
                .ToList();

            // Bước 4: lưu kỹ năng (thay kết quả phân tích cũ, kể cả kết quả dò bằng từ điển) và nhận xét của AI.
            await cvService.SaveParseResultAsync(cv.Id, cv.ParsedText, analyzer.ModelVersion, parsedBySkill.Values.ToList());

            AISuggestion record = new AISuggestion
            {
                StudentProfileId = profile.Id,
                CVId = cv.Id,
                TargetType = AISuggestionTargets.CV,
                SuggestionText = JsonSerializer.Serialize(analysis, StorageJsonOptions),
                ModelVersion = analyzer.ModelVersion
            };
            await aiSuggestionService.CreateAsync(record);

            return (analysis, parsedBySkill.Count);
        }

        // Lấy kết quả phân tích AI gần nhất của CV và đọc lại từ JSON; chưa có thì trả null.
        public async Task<(AISuggestion Record, CvAiAnalysis Analysis)?> GetLatestAsync(Guid cvId)
        {
            AISuggestion? record = await aiSuggestionService.GetLatestForCVAsync(cvId);
            if (record == null)
            {
                return null;
            }

            try
            {
                CvAiAnalysis? analysis = JsonSerializer.Deserialize<CvAiAnalysis>(record.SuggestionText);
                return analysis == null ? null : (record, analysis);
            }
            catch (JsonException)
            {
                // Bản ghi cũ không phải JSON của trang này: coi như chưa có kết quả.
                return null;
            }
        }
    }
}
