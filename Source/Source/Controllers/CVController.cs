
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;

namespace Source.Controllers
{
    [Authorize(Roles = "Student")]
    public class CVController : Controller
    {
        private readonly ICVService _cvService;
        private readonly IFileStorageService _fileStorageService;
        private readonly IStudentProfileService _studentProfileService;
        private readonly ISkillService _skillService;
        private readonly UserManager<User> _userManager;
        private readonly AppDbContext _dbContext;
        private readonly IWebHostEnvironment _env;
        private readonly ICvTextExtractor _cvTextExtractor;
        private readonly IRecruitmentTagService _tagService;

        public CVController(
            ICVService cvService,
            IFileStorageService fileStorageService,
            IStudentProfileService studentProfileService,
            ISkillService skillService,
            UserManager<User> userManager,
            AppDbContext dbContext,
            IWebHostEnvironment env,
            ICvTextExtractor cvTextExtractor,
            IRecruitmentTagService tagService)
        {
            _cvService = cvService;
            _fileStorageService = fileStorageService;
            _studentProfileService = studentProfileService;
            _skillService = skillService;
            _userManager = userManager;
            _dbContext = dbContext;
            _env = env;
            _cvTextExtractor = cvTextExtractor;
            _tagService = tagService;
        }

        // GET: /CV
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            StudentProfile? profile = await GetCurrentStudentProfileAsync();
            if (profile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            List<CV> cvs = await _cvService.GetByStudentAsync(profile.Id);
            List<StudentSkill> profileSkills = await _studentProfileService.GetSkillsAsync(profile.Id);

            var viewModel = new CVIndexViewModel
            {
                StudentProfile = profile,
                CVs = cvs,
                ProfileSkills = profileSkills,
                AvailableTags = await _tagService.GetActiveAsync(),
                CVTags = await _tagService.GetByCVsAsync(cvs.Select(cv => cv.Id).ToList())
            };

            return View(viewModel);
        }

        // POST: /CV/Upload
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload([Bind(Prefix = "UploadForm")] CVUploadInputModel model)
        {
            StudentProfile? profile = await GetCurrentStudentProfileAsync();
            if (profile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (model.CvFile == null || model.CvFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn tệp CV (.pdf hoặc .docx) để tải lên.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(model.Title))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập tiêu đề cho CV.";
                return RedirectToAction(nameof(Index));
            }

            FileUploadResult? uploadResult = null;
            try
            {
                // 1. Kiểm tra định dạng, dung lượng (<= 5MB), tính SHA-256 và tải lên Cloudinary
                uploadResult = await _fileStorageService.UploadCvAsync(model.CvFile);

                // 2. Đọc chữ trong CV ngay trên máy chủ để AI phân tích sau (null nếu là ảnh scan / không đọc được)
                string? cvText = await _cvTextExtractor.ExtractAsync(model.CvFile, uploadResult.ContentType);

                // 3. Lưu thông tin phiên bản CV vào SQL Server
                var cvEntity = new CV
                {
                    Title = model.Title.Trim(),
                    LanguageCode = model.LanguageCode,
                    FileName = uploadResult.FileName,
                    StoragePath = uploadResult.StoragePath,
                    ContentType = uploadResult.ContentType,
                    FileSizeBytes = uploadResult.FileSizeBytes,
                    FileHashSha256 = uploadResult.FileHashSha256,
                    ParsedText = cvText
                };

                // Kiểm tra tag trước khi lưu để không phải xóa CV nếu tag sai
                List<Guid> tagIds = await _tagService.ValidateSelectionAsync(model.TagIds);

                CV createdCv = await _cvService.UploadAsync(profile.Id, cvEntity);
                if (tagIds.Count > 0)
                {
                    await _cvService.SetTagsAsync(profile.Id, createdCv.Id, tagIds);
                }
                TempData["SuccessMessage"] = cvText is null
                    ? $"Đã tải lên CV \"{createdCv.Title}\". Không đọc được chữ trong tệp (có thể là ảnh scan), nên AI sẽ không phân tích được CV này."
                    : $"Đã tải lên CV \"{createdCv.Title}\" và đọc được nội dung để AI phân tích.";
            }
            catch (Exception ex)
            {
                // Nếu đã đẩy tệp lên Cloudinary nhưng lưu DB thất bại (ví dụ trùng SHA-256), xóa tệp trên cloud
                if (uploadResult != null)
                {
                    await _fileStorageService.DeleteFileAsync(uploadResult.StoragePath);
                }

                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /CV/UpdateTags/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTags(Guid id, List<Guid>? tagIds)
        {
            StudentProfile? profile = await GetCurrentStudentProfileAsync();
            if (profile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                await _cvService.SetTagsAsync(profile.Id, id, tagIds);
                TempData["SuccessMessage"] = "Đã cập nhật tag ngành của CV.";
            }
            catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /CV/SetDefault/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(Guid id)
        {
            StudentProfile? profile = await GetCurrentStudentProfileAsync();
            if (profile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                await _cvService.SetDefaultAsync(profile.Id, id);
                TempData["SuccessMessage"] = "Đã đặt CV mặc định thành công.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /CV/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            StudentProfile? profile = await GetCurrentStudentProfileAsync();
            if (profile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                await _cvService.DeleteAsync(profile.Id, id);
                TempData["SuccessMessage"] = "Đã xóa CV khỏi danh sách.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: /CV/ReviewSkills/{id}
        [HttpGet]
        public async Task<IActionResult> ReviewSkills(Guid id)
        {
            StudentProfile? profile = await GetCurrentStudentProfileAsync();
            if (profile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            CV? cv = await _cvService.GetForStudentAsync(profile.Id, id);
            if (cv == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy CV yêu cầu.";
                return RedirectToAction(nameof(Index));
            }

            List<CVParsedSkill> parsedSkills = await _cvService.GetParsedSkillsAsync(cv.Id);
            List<StudentSkill> existingSkills = await _studentProfileService.GetSkillsAsync(profile.Id);
            Dictionary<Guid, StudentSkill> existingSkillMap = existingSkills.ToDictionary(s => s.SkillId);

            var parsedItems = new List<ParsedSkillItemViewModel>();
            foreach (CVParsedSkill item in parsedSkills)
            {
                string skillName = item.Skill?.Name
                    ?? (await _skillService.GetByIdAsync(item.SkillId))?.Name
                    ?? "Kỹ năng";

                bool hasExisting = existingSkillMap.TryGetValue(item.SkillId, out StudentSkill? existing);

                parsedItems.Add(new ParsedSkillItemViewModel
                {
                    SkillId = item.SkillId,
                    SkillName = skillName,
                    Confidence = item.Confidence,
                    EvidenceText = item.EvidenceText,
                    IsSelected = true,
                    AlreadyInProfile = hasExisting,
                    ProficiencyLevel = hasExisting ? existing!.ProficiencyLevel : (byte)3,
                    YearsOfExperience = hasExisting ? existing!.YearsOfExperience : null
                });
            }

            var viewModel = new CVReviewSkillsViewModel
            {
                CV = cv,
                ParsedSkills = parsedItems,
                ExistingProfileSkills = existingSkills
            };

            return View(viewModel);
        }

        // POST: /CV/ConfirmSkills
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmSkills(CVConfirmSkillsViewModel model)
        {
            StudentProfile? profile = await GetCurrentStudentProfileAsync();
            if (profile == null)
            {
                return RedirectToAction("Login", "Account");
            }

            CV? cv = await _cvService.GetForStudentAsync(profile.Id, model.CVId);
            if (cv == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy CV yêu cầu.";
                return RedirectToAction(nameof(Index));
            }

            int updatedCount = 0;

            try
            {
                // 1. Lưu các kỹ năng do AI trích xuất đã được sinh viên xác nhận
                foreach (ParsedSkillItemViewModel item in model.ParsedSkills.Where(s => s.IsSelected))
                {
                    byte level = item.ProficiencyLevel is >= 1 and <= 5 ? item.ProficiencyLevel : (byte)3;
                    decimal? years = item.YearsOfExperience is >= 0 ? item.YearsOfExperience : null;

                    await _studentProfileService.SetSkillAsync(profile.Id, item.SkillId, level, years);
                    updatedCount++;
                }

                // 2. Lưu các kỹ năng sinh viên tự thêm thủ công (dùng khi chỉnh sửa hoặc AI lỗi)
                foreach (ManualSkillInputModel manual in model.ManualSkills)
                {
                    if (string.IsNullOrWhiteSpace(manual.SkillName))
                    {
                        continue;
                    }

                    byte category = manual.Category is >= 1 and <= 4 ? manual.Category : (byte)1;
                    Skill skill = await _skillService.GetOrCreateAsync(manual.SkillName.Trim(), category);

                    byte level = manual.ProficiencyLevel is >= 1 and <= 5 ? manual.ProficiencyLevel : (byte)3;
                    decimal? years = manual.YearsOfExperience is >= 0 ? manual.YearsOfExperience : null;

                    await _studentProfileService.SetSkillAsync(profile.Id, skill.Id, level, years);
                    updatedCount++;
                }

                if (updatedCount > 0)
                {
                    TempData["SuccessMessage"] = $"Đã cập nhật {updatedCount} kỹ năng vào hồ sơ sinh viên.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Bạn chưa chọn hoặc nhập kỹ năng nào để lưu.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(ReviewSkills), new { id = model.CVId });
        }

        // GET: /CV/SearchSkills?term=... (Gợi ý kỹ năng từ danh mục)
        [HttpGet]
        public async Task<IActionResult> SearchSkills(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return Json(Array.Empty<object>());
            }

            List<Skill> skills = await _skillService.SearchAsync(term.Trim());
            var result = skills.Select(s => new { id = s.Id, name = s.Name });
            return Json(result);
        }

        // ===== Lấy hồ sơ sinh viên hiện tại (hỗ trợ chạy thử dữ liệu mẫu khi chưa có trang Login) =====
        private async Task<StudentProfile?> GetCurrentStudentProfileAsync()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                string? rawUserId = _userManager.GetUserId(User);
                if (!Guid.TryParse(rawUserId, out Guid userId))
                {
                    return null;
                }

                StudentProfile? profile = await _studentProfileService.GetByUserIdAsync(userId);
                if (profile == null && User.IsInRole("Student"))
                {
                    User? currentUser = await _userManager.GetUserAsync(User);
                    string fallbackName = currentUser?.Email ?? "Sinh viên";
                    profile = await _studentProfileService.CreateAsync(userId, fallbackName);
                }

                return profile;
            }

            // Chế độ xem trước trên môi trường Development khi nhóm trưởng chưa hoàn tất trang Đăng nhập:
            // Tự lấy 1 hồ sơ sinh viên mẫu đã nạp từ SeedData.sql để bạn test đầy đủ chức năng.
            if (_env.IsDevelopment())
            {
                return await _dbContext.StudentProfiles
                    .Where(sp => sp.DeletedAt == null)
                    .OrderByDescending(sp => sp.CVs.Any(c => c.DeletedAt == null))
                    .FirstOrDefaultAsync();
            }

            return null;
        }
    }
}