using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt IAISuggestionService.
    /// </summary>
    public class AISuggestionService : IAISuggestionService
    {
        private readonly IAISuggestionRepository _suggestionRepository;
        private readonly IStudentProfileRepository _studentProfileRepository;

        public AISuggestionService(
            IAISuggestionRepository suggestionRepository,
            IStudentProfileRepository studentProfileRepository)
        {
            _suggestionRepository = suggestionRepository;
            _studentProfileRepository = studentProfileRepository;
        }

        // Lấy các gợi ý của sinh viên.
        public async Task<List<AISuggestion>> GetByStudentAsync(Guid studentProfileId, int take)
        {
            List<AISuggestion> suggestions = await _suggestionRepository.GetByStudentAsync(studentProfileId, take);
            return suggestions;
        }

        // Lấy góp ý mới nhất cho một CV.
        public async Task<AISuggestion?> GetLatestForCVAsync(Guid cvId)
        {
            AISuggestion? suggestion = await _suggestionRepository.GetLatestByCVAsync(cvId, AISuggestionTargets.CV);
            return suggestion;
        }

        // Lấy nhận xét so sánh CV - tin mới nhất.
        public async Task<AISuggestion?> GetLatestForCVAndJobAsync(Guid cvId, Guid jobPostingId)
        {
            AISuggestion? suggestion = await _suggestionRepository.GetLatestByCVAndJobAsync(cvId, jobPostingId);
            return suggestion;
        }

        // Lưu gợi ý mới.
        public async Task<AISuggestion> CreateAsync(AISuggestion suggestionData)
        {
            // Bước 1: kiểm tra theo ràng buộc của DB.
            if (suggestionData.TargetType < 1 || suggestionData.TargetType > 2)
            {
                throw new ArgumentException("Đối tượng góp ý không hợp lệ.");
            }
            // AI phải góp ý dựa trên một CV hoặc một đoạn văn bản sinh viên nhập.
            if (suggestionData.CVId == null && string.IsNullOrWhiteSpace(suggestionData.InputText))
            {
                throw new ArgumentException("Cần có CV hoặc nội dung để AI góp ý.");
            }
            if (string.IsNullOrWhiteSpace(suggestionData.SuggestionText))
            {
                throw new ArgumentException("Nội dung gợi ý không được để trống.");
            }

            StudentProfile? studentProfile = await _studentProfileRepository.GetByIdAsync(suggestionData.StudentProfileId);
            if (studentProfile is null || !studentProfile.AllowAIProcessing)
            {
                throw new InvalidOperationException("Sinh viên chưa cho phép AI xử lý hồ sơ này.");
            }

            // Bước 2: tạo và lưu. CreatedAt do DB tự gán.
            AISuggestion newSuggestion = new AISuggestion();
            newSuggestion.StudentProfileId = suggestionData.StudentProfileId;
            newSuggestion.CVId = suggestionData.CVId;
            newSuggestion.JobPostingId = suggestionData.JobPostingId;
            newSuggestion.TargetType = suggestionData.TargetType;
            newSuggestion.InputText = TextHelper.TrimOrNull(suggestionData.InputText);
            newSuggestion.SuggestionText = suggestionData.SuggestionText;
            newSuggestion.ModelVersion = suggestionData.ModelVersion;

            await _suggestionRepository.AddAsync(newSuggestion);
            await _suggestionRepository.SaveChangesAsync();
            return newSuggestion;
        }

        // Chấm điểm gợi ý.
        public async Task RateAsync(Guid suggestionId, Guid studentProfileId, byte rating)
        {
            // Bước 1: điểm từ 1 đến 5.
            if (rating < 1 || rating > 5)
            {
                throw new ArgumentException("Điểm đánh giá phải từ 1 đến 5.");
            }

            // Bước 2: gợi ý phải thuộc về sinh viên.
            AISuggestion? suggestion = await _suggestionRepository.GetByIdAsync(suggestionId);
            if (suggestion == null || suggestion.StudentProfileId != studentProfileId)
            {
                throw new KeyNotFoundException("Không tìm thấy gợi ý.");
            }

            // Bước 3: lưu điểm.
            suggestion.Rating = rating;
            await _suggestionRepository.SaveChangesAsync();
        }
    }
}
