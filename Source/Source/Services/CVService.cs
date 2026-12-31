using Source.Constants;
using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ICVService.
    /// </summary>
    public class CVService : ICVService
    {
        // Dung lượng tối đa của tệp CV: 5 MB (khớp ràng buộc CHECK trong DB).
        private const int MaxFileSizeBytes = 5 * 1024 * 1024;

        // Các loại tệp được phép: PDF và Word (.docx).
        private const string PdfContentType = "application/pdf";
        private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        private readonly ICVRepository _cvRepository;
        private readonly ICVParsedSkillRepository _parsedSkillRepository;
        private readonly IStudentProfileRepository _studentProfileRepository;
        private readonly IRecruitmentTagRepository _tagRepository;
        private readonly IRecruitmentTagService _tagService;

        public CVService(
            ICVRepository cvRepository,
            ICVParsedSkillRepository parsedSkillRepository,
            IStudentProfileRepository studentProfileRepository,
            IRecruitmentTagRepository tagRepository,
            IRecruitmentTagService tagService)
        {
            _cvRepository = cvRepository;
            _parsedSkillRepository = parsedSkillRepository;
            _studentProfileRepository = studentProfileRepository;
            _tagRepository = tagRepository;
            _tagService = tagService;
        }

        // Gắn tag tuyển dụng cho CV (thay toàn bộ tag cũ). CV chỉ nộp được vào tin có tag trùng.
        public async Task SetTagsAsync(Guid studentProfileId, Guid cvId, IEnumerable<Guid>? tagIds)
        {
            // Bước 1: CV phải thuộc về sinh viên.
            await GetOwnedCVAsync(studentProfileId, cvId);

            // Bước 2: kiểm tra tag (tồn tại, đang dùng, tối đa 5) rồi thay.
            List<Guid> validTagIds = await _tagService.ValidateSelectionAsync(tagIds);
            await _tagRepository.ReplaceCVTagsAsync(cvId, validTagIds);
            await _tagRepository.SaveChangesAsync();
        }

        // Lọc CV theo tag (cho nhà tuyển dụng tìm ứng viên): CV mặc định của sinh viên đang tìm việc,
        // có ít nhất một tag trong danh sách.
        public async Task<List<CV>> FilterByTagsAsync(IEnumerable<Guid> tagIds, int take)
        {
            List<Guid> ids = tagIds.Where(id => id != Guid.Empty).Distinct().ToList();
            if (ids.Count == 0)
            {
                return [];
            }
            if (take < 1 || take > 100)
            {
                take = 50;
            }

            List<CV> cvs = await _cvRepository.GetOpenToWorkDefaultsByTagsAsync(ids, take);
            return cvs;
        }

        // Lấy các CV của sinh viên.
        public async Task<List<CV>> GetByStudentAsync(Guid studentProfileId)
        {
            List<CV> cvs = await _cvRepository.GetByStudentAsync(studentProfileId);
            return cvs;
        }

        // Lấy CV mặc định của sinh viên.
        public async Task<CV?> GetDefaultAsync(Guid studentProfileId)
        {
            CV? cv = await _cvRepository.GetDefaultAsync(studentProfileId);
            return cv;
        }

        // Lấy một CV của sinh viên.
        public async Task<CV?> GetForStudentAsync(Guid studentProfileId, Guid cvId)
        {
            CV? cv = await _cvRepository.GetByIdAsync(cvId);
            if (cv == null || cv.StudentProfileId != studentProfileId)
            {
                return null;
            }
            return cv;
        }

        // Ghi nhận CV mới.
        public async Task<CV> UploadAsync(Guid studentProfileId, CV fileInfo)
        {
            // Bước 1: kiểm tra loại tệp, dung lượng, ngôn ngữ theo ràng buộc của DB.
            if (fileInfo.ContentType != PdfContentType && fileInfo.ContentType != DocxContentType)
            {
                throw new ArgumentException("Chỉ chấp nhận tệp PDF hoặc Word (.docx).");
            }
            if (fileInfo.FileSizeBytes <= 0 || fileInfo.FileSizeBytes > MaxFileSizeBytes)
            {
                throw new ArgumentException("Tệp CV phải nhỏ hơn hoặc bằng 5 MB.");
            }
            string languageCode = fileInfo.LanguageCode.Trim().ToLowerInvariant();
            if (languageCode != LanguageCodes.Vietnamese && languageCode != LanguageCodes.English)
            {
                throw new ArgumentException("Ngôn ngữ CV chỉ có thể là 'vi' hoặc 'en'.");
            }
            if (string.IsNullOrWhiteSpace(fileInfo.Title))
            {
                throw new ArgumentException("Vui lòng đặt tên cho CV.");
            }

            // Bước 2: không cho tải lại đúng tệp đã có (so sánh mã băm).
            CV? duplicate = await _cvRepository.GetByFileHashAsync(studentProfileId, fileInfo.FileHashSha256);
            if (duplicate != null)
            {
                throw new InvalidOperationException("Bạn đã tải lên tệp này trước đó (CV: " + duplicate.Title + ").");
            }

            // Bước 3: nếu sinh viên chưa có CV mặc định thì CV này trở thành mặc định.
            CV? currentDefault = await _cvRepository.GetDefaultAsync(studentProfileId);
            bool isFirstDefault = currentDefault == null;

            // Bước 4: tạo bản ghi CV. ParseStatus mặc định là "Chờ phân tích".
            CV newCv = new CV();
            newCv.StudentProfileId = studentProfileId;
            newCv.Title = fileInfo.Title.Trim();
            newCv.LanguageCode = languageCode;
            newCv.FileName = fileInfo.FileName;
            newCv.StoragePath = fileInfo.StoragePath;
            newCv.ContentType = fileInfo.ContentType;
            newCv.FileSizeBytes = fileInfo.FileSizeBytes;
            newCv.FileHashSha256 = fileInfo.FileHashSha256;
            newCv.IsDefault = isFirstDefault;
            newCv.ParseStatus = CVParseStatuses.Pending;
            // Chữ đọc từ tệp lúc tải lên; AI phân tích dựa trên nội dung này (ParseStatus vẫn "Chờ phân tích")
            newCv.ParsedText = TextHelper.TrimOrNull(fileInfo.ParsedText);

            // Bước 5: lưu.
            await _cvRepository.AddAsync(newCv);
            await _cvRepository.SaveChangesAsync();
            return newCv;
        }

        // CV đã dùng trong hồ sơ ứng tuyển chưa.
        public async Task<bool> IsUsedInApplicationsAsync(Guid cvId)
        {
            bool used = await _cvRepository.IsUsedInApplicationsAsync(cvId);
            return used;
        }

        // Sửa tiêu đề và ngôn ngữ của CV.
        public async Task UpdateInfoAsync(Guid studentProfileId, Guid cvId, string title, string languageCode)
        {
            CV cv = await GetOwnedCVAsync(studentProfileId, cvId);
            cv.Title = ValidateTitle(title);
            cv.LanguageCode = ValidateLanguage(languageCode);
            await _cvRepository.SaveChangesAsync();
        }

        // Thay tệp CV: cập nhật thông tin tệp, xóa kết quả phân tích cũ. Trả về đường dẫn tệp cũ để xóa trên kho.
        public async Task<string> ReplaceFileAsync(Guid studentProfileId, Guid cvId, CV fileInfo)
        {
            // Bước 1: CV phải thuộc về sinh viên và chưa được dùng để ứng tuyển
            // (nhà tuyển dụng phải xem đúng tệp sinh viên đã nộp).
            CV cv = await GetOwnedCVAsync(studentProfileId, cvId);
            if (await _cvRepository.IsUsedInApplicationsAsync(cvId))
            {
                throw new InvalidOperationException("CV này đã được dùng để ứng tuyển nên không thể thay tệp. Hãy tải lên một CV mới.");
            }

            // Bước 2: kiểm tra tệp mới như lúc tải lên.
            if (fileInfo.ContentType != PdfContentType && fileInfo.ContentType != DocxContentType)
            {
                throw new ArgumentException("Chỉ chấp nhận tệp PDF hoặc Word (.docx).");
            }
            if (fileInfo.FileSizeBytes <= 0 || fileInfo.FileSizeBytes > MaxFileSizeBytes)
            {
                throw new ArgumentException("Tệp CV phải nhỏ hơn hoặc bằng 5 MB.");
            }
            CV? duplicate = await _cvRepository.GetByFileHashAsync(studentProfileId, fileInfo.FileHashSha256);
            if (duplicate != null)
            {
                throw new InvalidOperationException(duplicate.Id == cvId
                    ? "Tệp mới giống hệt tệp hiện tại."
                    : "Bạn đã tải lên tệp này trước đó (CV: " + duplicate.Title + ").");
            }

            // Bước 3: xóa kỹ năng trích xuất từ tệp cũ.
            List<CVParsedSkill> oldSkills = await _parsedSkillRepository.GetByCVAsync(cvId);
            foreach (CVParsedSkill oldSkill in oldSkills)
            {
                _parsedSkillRepository.Remove(oldSkill);
            }

            // Bước 4: cập nhật thông tin tệp, đưa về trạng thái "Chờ phân tích".
            string oldStoragePath = cv.StoragePath;
            cv.FileName = fileInfo.FileName;
            cv.StoragePath = fileInfo.StoragePath;
            cv.ContentType = fileInfo.ContentType;
            cv.FileSizeBytes = fileInfo.FileSizeBytes;
            cv.FileHashSha256 = fileInfo.FileHashSha256;
            cv.ParsedText = TextHelper.TrimOrNull(fileInfo.ParsedText);
            cv.ParseStatus = CVParseStatuses.Pending;
            cv.ParsedAt = null;
            cv.ParserModelVersion = null;

            await _cvRepository.SaveChangesAsync();
            return oldStoragePath;
        }

        // Kiểm tra tiêu đề CV: bắt buộc, tối đa 150 ký tự. Trả về tiêu đề đã cắt khoảng trắng.
        private static string ValidateTitle(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Vui lòng đặt tên cho CV.");
            }
            string trimmed = title.Trim();
            if (trimmed.Length > 150)
            {
                throw new ArgumentException("Tiêu đề CV tối đa 150 ký tự.");
            }
            return trimmed;
        }

        // Kiểm tra ngôn ngữ CV chỉ là vi hoặc en.
        private static string ValidateLanguage(string? languageCode)
        {
            string code = (languageCode ?? string.Empty).Trim().ToLowerInvariant();
            if (code != LanguageCodes.Vietnamese && code != LanguageCodes.English)
            {
                throw new ArgumentException("Ngôn ngữ CV chỉ có thể là 'vi' hoặc 'en'.");
            }
            return code;
        }

        // Chọn CV mặc định.
        public async Task SetDefaultAsync(Guid studentProfileId, Guid cvId)
        {
            // Bước 1: CV phải thuộc về sinh viên.
            CV cv = await GetOwnedCVAsync(studentProfileId, cvId);
            if (cv.IsDefault)
            {
                return;   // đã là mặc định rồi
            }

            // Bước 2: bỏ cờ mặc định của CV cũ và LƯU NGAY.
            // DB chỉ cho phép một CV mặc định mỗi sinh viên, nên phải lưu bước này trước khi đặt CV mới.
            CV? currentDefault = await _cvRepository.GetDefaultAsync(studentProfileId);
            if (currentDefault != null)
            {
                currentDefault.IsDefault = false;
                await _cvRepository.SaveChangesAsync();
            }

            // Bước 3: đặt CV mới làm mặc định rồi lưu.
            cv.IsDefault = true;
            await _cvRepository.SaveChangesAsync();
        }

        // Xóa mềm CV.
        public async Task DeleteAsync(Guid studentProfileId, Guid cvId)
        {
            // Bước 1: CV phải thuộc về sinh viên.
            CV cv = await GetOwnedCVAsync(studentProfileId, cvId);
            bool wasDefault = cv.IsDefault;

            // Bước 2: xóa mềm và bỏ cờ mặc định, lưu ngay.
            // Các hồ sơ ứng tuyển cũ vẫn tham chiếu tới CV này nên không xóa hẳn.
            cv.DeletedAt = DateTime.UtcNow;
            cv.IsDefault = false;
            await _cvRepository.SaveChangesAsync();

            // Bước 3: nếu vừa xóa CV mặc định thì chọn CV mới nhất còn lại làm mặc định.
            if (wasDefault)
            {
                List<CV> remainingCvs = await _cvRepository.GetByStudentAsync(studentProfileId);
                if (remainingCvs.Count > 0)
                {
                    // Danh sách đã sắp xếp mới nhất trước; lấy lại bản có theo dõi để sửa.
                    CV? newestCv = await _cvRepository.GetByIdAsync(remainingCvs[0].Id);
                    if (newestCv != null)
                    {
                        newestCv.IsDefault = true;
                        await _cvRepository.SaveChangesAsync();
                    }
                }
            }
        }

        // Lấy các CV chờ phân tích.
        public async Task<List<CV>> GetPendingParseAsync(int take)
        {
            List<CV> cvs = await _cvRepository.GetPendingParseAsync(take);
            return cvs;
        }

        // Lấy các kỹ năng trích xuất từ CV.
        public async Task<List<CVParsedSkill>> GetParsedSkillsAsync(Guid cvId)
        {
            List<CVParsedSkill> skills = await _parsedSkillRepository.GetByCVAsync(cvId);
            return skills;
        }

        // Lưu kết quả phân tích thành công.
        public async Task SaveParseResultAsync(Guid cvId, string parsedText, string modelVersion, List<CVParsedSkill> parsedSkills)
        {
            // Bước 1: tìm CV.
            CV? cv = await _cvRepository.GetByIdAsync(cvId);
            if (cv == null)
            {
                throw new KeyNotFoundException("Không tìm thấy CV.");
            }

            StudentProfile? studentProfile = await _studentProfileRepository.GetByIdAsync(cv.StudentProfileId);
            if (studentProfile is null || !studentProfile.AllowAIProcessing)
            {
                throw new InvalidOperationException("Sinh viên chưa cho phép AI xử lý hồ sơ này.");
            }

            // Bước 2: xóa các kỹ năng trích xuất của lần phân tích trước (nếu có).
            List<CVParsedSkill> oldSkills = await _parsedSkillRepository.GetByCVAsync(cvId);
            foreach (CVParsedSkill oldSkill in oldSkills)
            {
                _parsedSkillRepository.Remove(oldSkill);
            }

            // Bước 3: thêm các kỹ năng mới. Độ tin cậy phải từ 0 đến 1.
            foreach (CVParsedSkill parsedSkill in parsedSkills)
            {
                if (parsedSkill.Confidence < 0 || parsedSkill.Confidence > 1)
                {
                    throw new ArgumentException("Độ tin cậy của kỹ năng phải từ 0 đến 1.");
                }

                CVParsedSkill newSkill = new CVParsedSkill();
                newSkill.CVId = cvId;
                newSkill.SkillId = parsedSkill.SkillId;
                newSkill.Confidence = parsedSkill.Confidence;
                newSkill.EvidenceText = TextHelper.TrimOrNull(parsedSkill.EvidenceText);
                await _parsedSkillRepository.AddAsync(newSkill);
            }

            // Bước 4: cập nhật trạng thái CV.
            cv.ParseStatus = CVParseStatuses.Parsed;
            cv.ParsedAt = DateTime.UtcNow;
            cv.ParserModelVersion = modelVersion;
            cv.ParsedText = parsedText;

            // Bước 5: lưu tất cả trong một transaction.
            await _cvRepository.SaveChangesAsync();
        }

        // Ghi nhận phân tích thất bại.
        public async Task MarkParseFailedAsync(Guid cvId, string modelVersion)
        {
            CV? cv = await _cvRepository.GetByIdAsync(cvId);
            if (cv == null)
            {
                throw new KeyNotFoundException("Không tìm thấy CV.");
            }

            cv.ParseStatus = CVParseStatuses.Failed;
            cv.ParsedAt = DateTime.UtcNow;
            cv.ParserModelVersion = modelVersion;
            await _cvRepository.SaveChangesAsync();
        }

        // Hàm phụ: tìm CV và kiểm tra nó thuộc về sinh viên; báo lỗi nếu không.
        private async Task<CV> GetOwnedCVAsync(Guid studentProfileId, Guid cvId)
        {
            CV? cv = await _cvRepository.GetByIdAsync(cvId);
            if (cv == null || cv.StudentProfileId != studentProfileId)
            {
                throw new KeyNotFoundException("Không tìm thấy CV.");
            }
            return cv;
        }
    }
}
