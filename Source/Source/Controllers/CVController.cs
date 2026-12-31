
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.AI;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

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
        private readonly ICvSkillExtractor _cvSkillExtractor;
        private readonly ICvAiAnalysisService _cvAiAnalysisService;
        private readonly ILogger<CVController> _logger;

        public CVController(
            ICVService cvService,
            IFileStorageService fileStorageService,
            IStudentProfileService studentProfileService,
            ISkillService skillService,
            UserManager<User> userManager,
            AppDbContext dbContext,
            IWebHostEnvironment env,
            ICvTextExtractor cvTextExtractor,
            IRecruitmentTagService tagService,
            ICvSkillExtractor cvSkillExtractor,
            ICvAiAnalysisService cvAiAnalysisService,
            ILogger<CVController> logger)
        {
            _cvAiAnalysisService = cvAiAnalysisService;
            _logger = logger;
            _cvSkillExtractor = cvSkillExtractor;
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
        // Trang quản lý CV. Cách chạy: lấy hồ sơ sinh viên -> lấy các CV, kỹ năng và tag của từng CV -> hiện danh sách.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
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
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/Upload
        // Tải CV mới. Cách chạy: kiểm tra có tệp và tiêu đề -> tải lên Cloudinary -> đọc chữ -> lưu DB -> dò kỹ năng.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload([Bind(Prefix = "UploadForm")] CVUploadInputModel model)
        {
            try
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
                    if (cvText is null)
                    {
                        TempData["SuccessMessage"] = $"Đã tải lên CV \"{createdCv.Title}\". Không đọc được chữ trong tệp (có thể là ảnh scan), nên hệ thống không tìm được kỹ năng trong CV này.";
                    }
                    else
                    {
                        // 4. Dò kỹ năng trong CV bằng từ điển kỹ năng (dùng cho bộ lọc "Phù hợp với CV").
                        // CV đã lưu xong: lỗi ở bước này không được rơi xuống catch bên dưới (sẽ xóa nhầm tệp trên cloud).
                        int? foundCount;
                        try
                        {
                            foundCount = await AnalyzeSkillsAsync(createdCv.Id, cvText);
                        }
                        catch (Exception)
                        {
                            foundCount = 0;
                        }
                        TempData["SuccessMessage"] = foundCount is null
                            ? $"Đã tải lên CV \"{createdCv.Title}\". Bạn chưa cho phép hệ thống tự phân tích hồ sơ nên kỹ năng chưa được trích xuất."
                            : $"Đã tải lên CV \"{createdCv.Title}\" và tìm thấy {foundCount} kỹ năng. Hãy xác nhận kỹ năng để hồ sơ chính xác hơn.";
                    }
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
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /CV/Edit/{id}
        // Mở form sửa CV. Chỉ lấy CV của chính sinh viên; không thấy thì về danh sách.
        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            try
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

                return View(await BuildEditViewModelAsync(cv));
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/Edit/{id}
        // Lưu thay đổi CV. Đổi tiêu đề / ngôn ngữ trước, sau đó mới thay tệp (nếu có chọn tệp mới).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, CVEditViewModel model)
        {
            try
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

                if (!ModelState.IsValid)
                {
                    return View(await BuildEditViewModelAsync(cv, model));
                }

                // Bước 1: đổi tiêu đề và ngôn ngữ.
                try
                {
                    await _cvService.UpdateInfoAsync(profile.Id, id, model.Title, model.LanguageCode);
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                    return View(await BuildEditViewModelAsync(cv, model));
                }

                if (model.NewFile == null || model.NewFile.Length == 0)
                {
                    TempData["SuccessMessage"] = "Đã cập nhật thông tin CV.";
                    return RedirectToAction(nameof(Index));
                }

                // Bước 2: thay tệp. Tải tệp mới lên kho trước; lưu DB lỗi thì xóa tệp mới để không để rác trên cloud.
                FileUploadResult? uploadResult = null;
                try
                {
                    uploadResult = await _fileStorageService.UploadCvAsync(model.NewFile);
                    string? cvText = await _cvTextExtractor.ExtractAsync(model.NewFile, uploadResult.ContentType);

                    var fileInfo = new CV
                    {
                        FileName = uploadResult.FileName,
                        StoragePath = uploadResult.StoragePath,
                        ContentType = uploadResult.ContentType,
                        FileSizeBytes = uploadResult.FileSizeBytes,
                        FileHashSha256 = uploadResult.FileHashSha256,
                        ParsedText = cvText
                    };
                    string oldStoragePath = await _cvService.ReplaceFileAsync(profile.Id, id, fileInfo);
                    uploadResult = null;   // đã lưu vào DB: từ đây không được xóa tệp mới nữa

                    await _fileStorageService.DeleteFileAsync(oldStoragePath);

                    // Dò lại kỹ năng bằng từ điển cho tệp mới (giống lúc tải lên).
                    string message = "Đã cập nhật CV và thay tệp mới.";
                    if (cvText == null)
                    {
                        message += " Không đọc được chữ trong tệp mới (có thể là ảnh scan).";
                    }
                    else
                    {
                        try
                        {
                            int? foundCount = await AnalyzeSkillsAsync(id, cvText);
                            if (foundCount != null)
                            {
                                message += $" Tìm thấy {foundCount} kỹ năng trong tệp mới.";
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Lỗi khi dò kỹ năng cho CV {CvId} sau khi thay tệp", id);
                        }
                    }
                    TempData["SuccessMessage"] = message;
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
                {
                    ModelState.AddModelError(nameof(CVEditViewModel.NewFile), ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi thay tệp CV {CvId}", id);
                    ModelState.AddModelError(nameof(CVEditViewModel.NewFile), "Không thay được tệp, vui lòng thử lại.");
                }

                if (uploadResult != null)
                {
                    await _fileStorageService.DeleteFileAsync(uploadResult.StoragePath);
                }
                // Tiêu đề / ngôn ngữ đã lưu ở bước 1; chỉ phần thay tệp bị lỗi.
                CV? refreshed = await _cvService.GetForStudentAsync(profile.Id, id);
                return View(await BuildEditViewModelAsync(refreshed ?? cv, model));
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /CV/AiAnalysis/{id} (xem kết quả phân tích AI mới nhất)
        // Cách chạy: lấy CV của sinh viên và kết quả AI đã lưu gần nhất; chưa có kết quả thì trang mời bấm phân tích.
        [HttpGet]
        public async Task<IActionResult> AiAnalysis(Guid id)
        {
            try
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

                var latest = await _cvAiAnalysisService.GetLatestAsync(cv.Id);
                var viewModel = new CVAiAnalysisViewModel
                {
                    CV = cv,
                    Analysis = latest?.Analysis,
                    AnalyzedAt = latest?.Record.CreatedAt,
                    ModelVersion = latest?.Record.ModelVersion,
                    AllowAIProcessing = profile.AllowAIProcessing
                };
                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/AiAnalyze/{id} (gửi CV cho Gemini phân tích rồi lưu kết quả)
        // Cách chạy: service kiểm tra quyền dùng AI, gọi Gemini, lưu kết quả -> chuyển về trang xem kết quả.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AiAnalyze(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                StudentProfile? profile = await GetCurrentStudentProfileAsync();
                if (profile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                try
                {
                    var (_, matchedCount) = await _cvAiAnalysisService.AnalyzeAsync(profile, id, cancellationToken);
                    TempData["SuccessMessage"] = $"AI đã phân tích xong CV và tìm thấy {matchedCount} kỹ năng thuộc danh mục.";
                }
                catch (KeyNotFoundException ex)
                {
                    TempData["ErrorMessage"] = ex.Message;
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex) when (ex is InvalidOperationException or CvAiAnalysisException)
                {
                    TempData["ErrorMessage"] = ex.Message;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi phân tích CV {CvId} bằng AI", id);
                    TempData["ErrorMessage"] = "Đã xảy ra lỗi khi phân tích CV, vui lòng thử lại.";
                }

                return RedirectToAction(nameof(AiAnalysis), new { id });
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/UpdateTags/{id}
        // Đổi tag ngành của CV; tag quyết định CV được nộp vào những tin nào.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTags(Guid id, List<Guid>? tagIds)
        {
            try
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
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/SetDefault/{id}
        // Đặt CV mặc định, dùng cho gợi ý và bộ lọc việc làm phù hợp.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(Guid id)
        {
            try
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
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/Delete/{id}
        // Xóa CV của sinh viên, service tự chọn CV mặc định khác nếu cần.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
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
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /CV/ReviewSkills/{id}
        // Trang xác nhận kỹ năng tìm thấy trong CV. Cách chạy:
        // lấy kỹ năng đã dò được -> ghép với kỹ năng có sẵn trong hồ sơ để điền trước mức thành thạo -> sinh viên chọn kỹ năng muốn lưu.
        [HttpGet]
        public async Task<IActionResult> ReviewSkills(Guid id)
        {
            try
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
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/ConfirmSkills
        // Lưu các kỹ năng sinh viên đã chọn và kỹ năng tự nhập vào hồ sơ; giá trị sai được đưa về mặc định.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmSkills(CVConfirmSkillsViewModel model)
        {
            try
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
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /CV/AnalyzeSkills/{id} (dò lại kỹ năng từ nội dung CV đã đọc, dùng cho CV tải lên trước đây)
        // Cách chạy: CV phải đọc được chữ -> dò kỹ năng bằng từ điển -> thay kết quả cũ -> báo số kỹ năng tìm thấy.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AnalyzeSkills(Guid id)
        {
            try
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
                if (string.IsNullOrWhiteSpace(cv.ParsedText))
                {
                    TempData["ErrorMessage"] = "Không đọc được chữ trong CV này (có thể là ảnh scan). Hãy tải bản PDF xuất từ Word/Canva.";
                    return RedirectToAction(nameof(Index));
                }

                try
                {
                    int? foundCount = await AnalyzeSkillsAsync(cv.Id, cv.ParsedText);
                    if (foundCount is null)
                    {
                        TempData["ErrorMessage"] = "Bạn chưa cho phép hệ thống tự phân tích hồ sơ (mục Quyền riêng tư).";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = $"Đã phân tích CV \"{cv.Title}\": tìm thấy {foundCount} kỹ năng.";
                    }
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = ex.Message;
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /CV/SearchSkills?term=... (Gợi ý kỹ năng từ danh mục)
        // Cách chạy: JavaScript gọi khi gõ, trả danh sách kỹ năng khớp dạng JSON.
        [HttpGet]
        public async Task<IActionResult> SearchSkills(string term)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(term))
                {
                    return Json(Array.Empty<object>());
                }

                List<Skill> skills = await _skillService.SearchAsync(term.Trim());
                var result = skills.Select(s => new { id = s.Id, name = s.Name });
                return Json(result);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // Dữ liệu cho trang sửa CV; posted != null thì giữ lại giá trị người dùng vừa nhập.
        private async Task<CVEditViewModel> BuildEditViewModelAsync(CV cv, CVEditViewModel? posted = null)
        {
            try
            {
                return new CVEditViewModel
                {
                    Id = cv.Id,
                    Title = posted?.Title ?? cv.Title,
                    LanguageCode = posted?.LanguageCode ?? cv.LanguageCode.Trim(),
                    CurrentFileName = cv.FileName,
                    CurrentFileUrl = cv.StoragePath,
                    CurrentFileSizeBytes = cv.FileSizeBytes,
                    CanReplaceFile = !await _cvService.IsUsedInApplicationsAsync(cv.Id)
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(BuildEditViewModelAsync));
                throw;
            }
        }

        // Dò kỹ năng trong nội dung CV rồi lưu vào CVParsedSkills (thay kết quả cũ).
        // Trả về số kỹ năng tìm thấy, hoặc null nếu sinh viên không cho phép tự động xử lý hồ sơ.
        private async Task<int?> AnalyzeSkillsAsync(Guid cvId, string cvText)
        {
            try
            {
                List<CVParsedSkill> parsedSkills = await _cvSkillExtractor.ExtractAsync(cvText);
                try
                {
                    await _cvService.SaveParseResultAsync(cvId, cvText, _cvSkillExtractor.ModelVersion, parsedSkills);
                }
                catch (InvalidOperationException)
                {
                    // SaveParseResultAsync chặn khi AllowAIProcessing = false.
                    return null;
                }
                return parsedSkills.Count;
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(AnalyzeSkillsAsync));
                throw;
            }
        }

        // ===== Lấy hồ sơ sinh viên hiện tại (hỗ trợ chạy thử dữ liệu mẫu khi chưa có trang Login) =====
        // Cách chạy: lấy hồ sơ theo tài khoản đăng nhập, sinh viên chưa có hồ sơ thì tạo hồ sơ tối thiểu.
        private async Task<StudentProfile?> GetCurrentStudentProfileAsync()
        {
            try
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
            catch (Exception ex)
            {
                ex.AddStep(nameof(GetCurrentStudentProfileAsync));
                throw;
            }
        }
    }
}