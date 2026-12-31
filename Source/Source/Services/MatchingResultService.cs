using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IMatchingResultService.
    /// </summary>
    public class MatchingResultService : IMatchingResultService
    {
        private readonly IMatchingResultRepository _resultRepository;
        private readonly IMatchingResultSkillRepository _resultSkillRepository;
        private readonly ICVRepository _cvRepository;
        private readonly IStudentProfileRepository _studentProfileRepository;

        public MatchingResultService(
            IMatchingResultRepository resultRepository,
            IMatchingResultSkillRepository resultSkillRepository,
            ICVRepository cvRepository,
            IStudentProfileRepository studentProfileRepository)
        {
            _resultRepository = resultRepository;
            _resultSkillRepository = resultSkillRepository;
            _cvRepository = cvRepository;
            _studentProfileRepository = studentProfileRepository;
        }

        // Lấy kết quả mới nhất của một cặp CV - tin.
        public async Task<MatchingResult?> GetLatestAsync(Guid cvId, Guid jobPostingId)
        {
            MatchingResult? result = await _resultRepository.GetLatestAsync(cvId, jobPostingId);
            return result;
        }

        // Điểm mới nhất của nhiều CV với một tin, lấy một lần để không truy vấn từng CV.
        public Task<Dictionary<Guid, MatchingResult>> GetLatestForCVsAsync(Guid jobPostingId, IReadOnlyCollection<Guid> cvIds)
        {
            return _resultRepository.GetLatestForCVsAsync(jobPostingId, cvIds);
        }

        // Lấy các ứng viên phù hợp nhất với một tin.
        public async Task<List<MatchingResult>> GetTopCandidatesAsync(Guid jobPostingId, int take)
        {
            List<MatchingResult> results = await _resultRepository.GetLatestByJobPostingAsync(jobPostingId, take);
            Dictionary<Guid, string?> emails = await _studentProfileRepository.GetEmailsByUserIdsAsync(
                results
                    .Where(result => result.CV?.StudentProfile?.ShowEmailToEmployers == true)
                    .Select(result => result.CV!.StudentProfile!.UserId));
            foreach (MatchingResult result in results)
            {
                if (result.CV?.StudentProfile is not null)
                {
                    StudentProfile studentProfile = result.CV.StudentProfile;
                    emails.TryGetValue(studentProfile.UserId, out string? email);
                    StudentProfilePrivacyHelper.ApplyEmployerContactPreferences(studentProfile, email);
                }
            }
            return results;
        }

        // Lấy các tin phù hợp nhất với một CV.
        public async Task<List<MatchingResult>> GetTopJobsForCVAsync(Guid cvId, int take)
        {
            List<MatchingResult> results = await _resultRepository.GetLatestByCVAsync(cvId, take);
            return results;
        }

        // Lấy một kết quả kèm giải thích.
        public async Task<MatchingResult?> GetDetailAsync(Guid matchingResultId)
        {
            MatchingResult? result = await _resultRepository.GetDetailAsync(matchingResultId);
            return result;
        }

        // Lưu kết quả chấm mới.
        public async Task<MatchingResult> SaveResultAsync(MatchingResult resultData, List<MatchingResultSkill> skillDetails)
        {
            CV? cv = await _cvRepository.GetByIdAsync(resultData.CVId);
            StudentProfile? studentProfile = cv is null
                ? null
                : await _studentProfileRepository.GetByIdAsync(cv.StudentProfileId);
            if (studentProfile is null || !studentProfile.AllowAIProcessing)
            {
                throw new InvalidOperationException("Sinh viên chưa cho phép AI xử lý hồ sơ này.");
            }

            // Bước 1: kiểm tra điểm và các giá trị theo ràng buộc của DB.
            ValidateScore(resultData.Score, "Điểm tổng");
            ValidateOptionalScore(resultData.SkillScore, "Điểm kỹ năng");
            ValidateOptionalScore(resultData.ExperienceScore, "Điểm kinh nghiệm");
            ValidateOptionalScore(resultData.EducationScore, "Điểm học vấn");
            if (resultData.Trigger < 1 || resultData.Trigger > 5)
            {
                throw new ArgumentException("Sự kiện kích hoạt không hợp lệ.");
            }
            foreach (MatchingResultSkill detail in skillDetails)
            {
                if (detail.MatchType < 1 || detail.MatchType > 3)
                {
                    throw new ArgumentException("Loại so khớp kỹ năng không hợp lệ.");
                }
            }

            // Bước 2: kết quả cũ của cùng cặp CV - tin không còn là mới nhất. LƯU NGAY,
            // vì DB chỉ cho phép một kết quả "mới nhất" cho mỗi cặp CV - tin.
            MatchingResult? previousLatest = await _resultRepository.GetLatestAsync(resultData.CVId, resultData.JobPostingId);
            if (previousLatest != null)
            {
                previousLatest.IsLatest = false;
                await _resultRepository.SaveChangesAsync();
            }

            // Bước 3: tạo kết quả mới, đánh dấu là mới nhất. Tự sinh Id để bảng giải thích tham chiếu được.
            MatchingResult newResult = new MatchingResult();
            newResult.Id = Guid.CreateVersion7();
            newResult.CVId = resultData.CVId;
            newResult.JobPostingId = resultData.JobPostingId;
            newResult.ApplicationId = resultData.ApplicationId;
            newResult.Score = resultData.Score;
            newResult.SkillScore = resultData.SkillScore;
            newResult.ExperienceScore = resultData.ExperienceScore;
            newResult.EducationScore = resultData.EducationScore;
            newResult.ModelVersion = resultData.ModelVersion;
            newResult.Trigger = resultData.Trigger;
            newResult.Explanation = TextHelper.TrimOrNull(resultData.Explanation);
            newResult.IsLatest = true;
            await _resultRepository.AddAsync(newResult);

            // Bước 4: thêm giải thích theo từng kỹ năng.
            foreach (MatchingResultSkill detail in skillDetails)
            {
                MatchingResultSkill newDetail = new MatchingResultSkill();
                newDetail.MatchingResultId = newResult.Id;
                newDetail.SkillId = detail.SkillId;
                newDetail.MatchType = detail.MatchType;
                newDetail.Weight = detail.Weight;
                await _resultSkillRepository.AddAsync(newDetail);
            }

            // Bước 5: lưu kết quả mới và phần giải thích trong một transaction.
            await _resultRepository.SaveChangesAsync();
            return newResult;
        }

        // Hàm phụ: điểm phải nằm trong khoảng 0 - 100.
        private static void ValidateScore(decimal score, string label)
        {
            if (score < 0 || score > 100)
            {
                throw new ArgumentException(label + " phải từ 0 đến 100.");
            }
        }

        // Hàm phụ: điểm không bắt buộc; nếu có thì phải nằm trong khoảng 0 - 100.
        private static void ValidateOptionalScore(decimal? score, string label)
        {
            if (score != null)
            {
                ValidateScore(score.Value, label);
            }
        }
    }
}
