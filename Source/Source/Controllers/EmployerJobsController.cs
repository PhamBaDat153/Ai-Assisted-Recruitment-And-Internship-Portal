using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers
{
    [Authorize(Policy = "ApprovedEmployer")]
    public class EmployerJobsController : Controller
    {
        private readonly IJobPostingService _jobPostingService;
        private readonly IEmployerProfileService _employerProfileService;
        private readonly ICompanyRecruiterService _companyRecruiterService;
        private readonly ICompanyService _companyService;
        private readonly IIndustryService _industryService;
        private readonly ILocationService _locationService;
        private readonly ISkillService _skillService;
        private readonly IRecruitmentTagService _recruitmentTagService;
        private readonly UserManager<User> _userManager;

        public EmployerJobsController(
            IJobPostingService jobPostingService,
            IEmployerProfileService employerProfileService,
            ICompanyRecruiterService companyRecruiterService,
            ICompanyService companyService,
            IIndustryService industryService,
            ILocationService locationService,
            ISkillService skillService,
            IRecruitmentTagService recruitmentTagService,
            UserManager<User> userManager)
        {
            _jobPostingService = jobPostingService;
            _employerProfileService = employerProfileService;
            _companyRecruiterService = companyRecruiterService;
            _companyService = companyService;
            _industryService = industryService;
            _locationService = locationService;
            _skillService = skillService;
            _recruitmentTagService = recruitmentTagService;
            _userManager = userManager;
        }

        // GET: /EmployerJobs?status=...&keyword=...
        // Cách chạy: lấy mọi tin của công ty -> lọc theo trạng thái và từ khóa -> tính số lượng từng nhóm -> hiện danh sách.
        [HttpGet]
        public async Task<IActionResult> Index(byte? status = null, string? keyword = null)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                List<JobPosting> allPostings = await _jobPostingService.GetByCompanyAsync(ctx.Company.Id);
                List<Industry> industries = await _industryService.GetActiveAsync();
                List<Province> provinces = await _locationService.GetProvincesAsync();

                Dictionary<Guid, string> industryNames = industries.ToDictionary(i => i.Id, i => i.NameVi);
                Dictionary<int, string> provinceNames = provinces.ToDictionary(p => p.Code, p => p.Name);

                IEnumerable<JobPosting> filtered = allPostings;
                if (status.HasValue)
                {
                    filtered = filtered.Where(p => p.Status == status.Value);
                }

                string? trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
                if (trimmedKeyword != null)
                {
                    filtered = filtered.Where(p => p.JobPostingTranslations.Any(t =>
                        t.Title.Contains(trimmedKeyword, StringComparison.OrdinalIgnoreCase)));
                }

                var items = filtered.Select(p =>
                {
                    JobPostingTranslation? vi = p.JobPostingTranslations.FirstOrDefault(t =>
                        string.Equals(t.LanguageCode, LanguageCodes.Vietnamese, StringComparison.OrdinalIgnoreCase));
                    JobPostingTranslation? en = p.JobPostingTranslations.FirstOrDefault(t =>
                        string.Equals(t.LanguageCode, LanguageCodes.English, StringComparison.OrdinalIgnoreCase));

                    return new EmployerJobListItemViewModel
                    {
                        Id = p.Id,
                        TitleVi = vi?.Title ?? en?.Title ?? "(Chưa có tiêu đề)",
                        TitleEn = en?.Title,
                        IndustryName = industryNames.GetValueOrDefault(p.IndustryId, "—"),
                        ProvinceName = provinceNames.GetValueOrDefault(p.ProvinceCode, "—"),
                        JobType = p.JobType,
                        WorkMode = p.WorkMode,
                        Status = p.Status,
                        SalaryDisplay = JobPostingLocalizationHelper.FormatSalary(p, LanguageCodes.Vietnamese),
                        Headcount = p.Headcount,
                        ViewCount = p.ViewCount,
                        ApplicationDeadline = p.ApplicationDeadline,
                        CreatedAt = p.CreatedAt,
                        PublishedAt = p.PublishedAt
                    };
                }).ToList();

                var viewModel = new EmployerJobIndexViewModel
                {
                    CompanyName = ctx.Company.NameVi,
                    StatusFilter = status,
                    Keyword = trimmedKeyword,
                    TotalCount = allPostings.Count,
                    PublishedCount = allPostings.Count(p => p.Status == JobPostingStatuses.Published),
                    PendingReviewCount = allPostings.Count(p => p.Status == JobPostingStatuses.PendingReview),
                    DraftOrRejectedCount = allPostings.Count(p => p.Status == JobPostingStatuses.Draft || p.Status == JobPostingStatuses.Rejected),
                    ClosedOrExpiredCount = allPostings.Count(p => p.Status == JobPostingStatuses.Closed || p.Status == JobPostingStatuses.Expired),
                    Items = items
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /EmployerJobs/Details/{id}?lang=vi|en
        // Cách chạy: tin phải thuộc công ty (khác công ty trả 403) -> lấy nội dung theo ngôn ngữ, tag và lịch sử duyệt.
        [HttpGet]
        public async Task<IActionResult> Details(Guid id, string? lang = null)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                JobPosting? posting = await _jobPostingService.GetDetailAsync(id);
                if (posting == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng hoặc tin đã bị xóa.";
                    return RedirectToAction(nameof(Index));
                }

                if (posting.CompanyId != ctx.Company.Id)
                {
                    return Forbid();
                }

                var viewModel = new EmployerJobDetailViewModel
                {
                    Posting = posting,
                    Content = JobPostingLocalizationHelper.ResolveContent(posting, lang),
                    Tags = await _recruitmentTagService.GetByJobPostingAsync(posting.Id),
                    ReviewHistory = await _jobPostingService.GetReviewHistoryAsync(posting.Id)
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /EmployerJobs/Create
        // Mở form tạo tin với giá trị mặc định: thực tập, tại văn phòng, hạn nộp sau 30 ngày.
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                var model = new EmployerJobFormViewModel
                {
                    ApplicationDeadline = GetTodayVietnam().AddDays(30),
                    Headcount = 1,
                    JobType = JobTypes.Internship,
                    WorkMode = WorkModes.OnSite,
                    ExperienceLevel = JobPostingOptionCodes.ExpStudent,
                    SalaryPeriod = JobPostingOptionCodes.SalaryPerMonth
                };

                await PopulateFormLookupsAsync(model);
                return View(model);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /EmployerJobs/Create
        // Cách chạy: kiểm tra form -> tạo bản nháp -> lưu bản tiếng Anh, kỹ năng, tag -> gửi duyệt nếu bấm nút gửi.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmployerJobFormViewModel model)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                NormalizeSkills(model);
                await ValidateFormAsync(model, hasExistingEnglish: false);

                if (!ModelState.IsValid)
                {
                    await PopulateFormLookupsAsync(model);
                    return View(model);
                }

                JobPosting createdPosting;
                try
                {
                    JobPosting postingData = BuildPostingEntity(model);
                    JobPostingTranslation viContent = BuildTranslationEntity(LanguageCodes.Vietnamese, model.ViTitle, model.ViDescription, model.ViRequirements, model.ViBenefits);

                    createdPosting = await _jobPostingService.CreateDraftAsync(postingData, viContent, ctx.Profile.Id);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                    await PopulateFormLookupsAsync(model);
                    return View(model);
                }

                // Đã lưu thành công bản nháp -> các bước phụ (EN, Kỹ năng, Tag, Gửi duyệt) nếu lỗi sẽ chuyển sang trang Edit để tránh tạo trùng tin.
                try
                {
                    if (HasAnyEnglishInput(model))
                    {
                        JobPostingTranslation enContent = BuildTranslationEntity(
                            LanguageCodes.English,
                            model.EnTitle!,
                            model.EnDescription!,
                            model.EnRequirements!,
                            model.EnBenefits);
                        await _jobPostingService.SaveTranslationAsync(createdPosting.Id, enContent, ctx.Profile.Id);
                    }

                    await SyncSkillsAsync(createdPosting.Id, Array.Empty<Guid>(), model.Skills, ctx.Profile.Id);
                    await _jobPostingService.SetTagsAsync(createdPosting.Id, model.SelectedTagIds, ctx.Profile.Id);

                    if (string.Equals(model.SubmitAction, "submit", StringComparison.OrdinalIgnoreCase))
                    {
                        await _jobPostingService.SubmitForReviewAsync(createdPosting.Id, ctx.Profile.Id);
                        TempData["SuccessMessage"] = "Đã tạo tin tuyển dụng và gửi quản trị viên kiểm duyệt.";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = "Đã lưu bản nháp tin tuyển dụng thành công.";
                    }

                    return RedirectToAction(nameof(Details), new { id = createdPosting.Id });
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = $"Bản nháp đã được tạo nhưng có lỗi khi hoàn tất: {ex.Message}";
                    return RedirectToAction(nameof(Edit), new { id = createdPosting.Id });
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /EmployerJobs/Edit/{id}
        // Mở form sửa tin. Chỉ sửa được tin Nháp hoặc Bị từ chối; tin bị từ chối hiện kèm lý do gần nhất.
        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                JobPosting? posting = await _jobPostingService.GetDetailAsync(id);
                if (posting == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng.";
                    return RedirectToAction(nameof(Index));
                }

                if (posting.CompanyId != ctx.Company.Id)
                {
                    return Forbid();
                }

                if (posting.Status != JobPostingStatuses.Draft && posting.Status != JobPostingStatuses.Rejected)
                {
                    TempData["ErrorMessage"] = "Chỉ được chỉnh sửa tin đang ở trạng thái Nháp hoặc Bị từ chối.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                JobPostingTranslation? vi = posting.JobPostingTranslations.FirstOrDefault(t =>
                    string.Equals(t.LanguageCode, LanguageCodes.Vietnamese, StringComparison.OrdinalIgnoreCase));
                JobPostingTranslation? en = posting.JobPostingTranslations.FirstOrDefault(t =>
                    string.Equals(t.LanguageCode, LanguageCodes.English, StringComparison.OrdinalIgnoreCase));

                List<RecruitmentTag> currentTags = await _recruitmentTagService.GetByJobPostingAsync(posting.Id);
                string? rejectionReason = null;
                if (posting.Status == JobPostingStatuses.Rejected)
                {
                    List<JobPostingReview> reviews = await _jobPostingService.GetReviewHistoryAsync(posting.Id);
                    rejectionReason = reviews
                        .Where(r => r.Decision == JobPostingReviewDecisions.Rejected && !string.IsNullOrWhiteSpace(r.Reason))
                        .OrderByDescending(r => r.ReviewedAt ?? r.SubmittedAt)
                        .Select(r => r.Reason)
                        .FirstOrDefault();
                }

                var model = new EmployerJobFormViewModel
                {
                    Id = posting.Id,
                    CurrentStatus = posting.Status,
                    LatestRejectionReason = rejectionReason,
                    HasExistingEnglish = en != null,
                    IndustryId = posting.IndustryId,
                    JobType = posting.JobType,
                    WorkMode = posting.WorkMode,
                    ExperienceLevel = posting.ExperienceLevel,
                    IsSalaryNegotiable = posting.IsSalaryNegotiable,
                    SalaryMin = posting.SalaryMin,
                    SalaryMax = posting.SalaryMax,
                    SalaryPeriod = posting.SalaryPeriod ?? JobPostingOptionCodes.SalaryPerMonth,
                    Headcount = posting.Headcount,
                    DurationMonths = posting.DurationMonths,
                    MinAiMatchScore = posting.MinAiMatchScore,
                    ProvinceCode = posting.ProvinceCode,
                    WardCode = posting.WardCode,
                    StreetAddress = posting.StreetAddress,
                    ApplicationDeadline = posting.ApplicationDeadline,
                    ViTitle = vi?.Title ?? string.Empty,
                    ViDescription = vi?.Description ?? string.Empty,
                    ViRequirements = vi?.Requirements ?? string.Empty,
                    ViBenefits = vi?.Benefits,
                    EnTitle = en?.Title,
                    EnDescription = en?.Description,
                    EnRequirements = en?.Requirements,
                    EnBenefits = en?.Benefits,
                    Skills = posting.JobPostingSkills
                        .OrderByDescending(s => s.IsRequired)
                        .ThenBy(s => s.Skill?.Name)
                        .Select(s => new EmployerJobSkillInputModel
                        {
                            SkillId = s.SkillId,
                            SkillName = s.Skill?.Name ?? string.Empty,
                            IsRequired = s.IsRequired,
                            MinProficiencyLevel = s.MinProficiencyLevel
                        })
                        .ToList(),
                    SelectedTagIds = currentTags.Select(t => t.Id).ToList()
                };

                await PopulateFormLookupsAsync(model);
                return View(model);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /EmployerJobs/Edit/{id}
        // Cách chạy: kiểm tra quyền và trạng thái -> kiểm tra form -> lưu nội dung, bản dịch, kỹ năng, tag -> gửi duyệt nếu chọn.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, EmployerJobFormViewModel model)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                JobPosting? existing = await _jobPostingService.GetDetailAsync(id);
                if (existing == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng.";
                    return RedirectToAction(nameof(Index));
                }

                if (existing.CompanyId != ctx.Company.Id)
                {
                    return Forbid();
                }

                if (existing.Status != JobPostingStatuses.Draft && existing.Status != JobPostingStatuses.Rejected)
                {
                    TempData["ErrorMessage"] = "Chỉ được chỉnh sửa tin đang ở trạng thái Nháp hoặc Bị từ chối.";
                    return RedirectToAction(nameof(Details), new { id });
                }

                bool hasExistingEnglish = existing.JobPostingTranslations.Any(t =>
                    string.Equals(t.LanguageCode, LanguageCodes.English, StringComparison.OrdinalIgnoreCase));

                model.Id = id;
                model.CurrentStatus = existing.Status;
                model.HasExistingEnglish = hasExistingEnglish;

                NormalizeSkills(model);
                await ValidateFormAsync(model, hasExistingEnglish);

                if (!ModelState.IsValid)
                {
                    await PopulateFormLookupsAsync(model);
                    return View(model);
                }

                try
                {
                    JobPosting postingData = BuildPostingEntity(model);
                    await _jobPostingService.UpdateAsync(id, postingData, ctx.Profile.Id);

                    JobPostingTranslation viContent = BuildTranslationEntity(
                        LanguageCodes.Vietnamese,
                        model.ViTitle,
                        model.ViDescription,
                        model.ViRequirements,
                        model.ViBenefits);
                    await _jobPostingService.SaveTranslationAsync(id, viContent, ctx.Profile.Id);

                    if (HasAnyEnglishInput(model))
                    {
                        JobPostingTranslation enContent = BuildTranslationEntity(
                            LanguageCodes.English,
                            model.EnTitle!,
                            model.EnDescription!,
                            model.EnRequirements!,
                            model.EnBenefits);
                        await _jobPostingService.SaveTranslationAsync(id, enContent, ctx.Profile.Id);
                    }

                    List<Guid> existingSkillIds = existing.JobPostingSkills.Select(s => s.SkillId).ToList();
                    await SyncSkillsAsync(id, existingSkillIds, model.Skills, ctx.Profile.Id);
                    await _jobPostingService.SetTagsAsync(id, model.SelectedTagIds, ctx.Profile.Id);

                    if (string.Equals(model.SubmitAction, "submit", StringComparison.OrdinalIgnoreCase))
                    {
                        await _jobPostingService.SubmitForReviewAsync(id, ctx.Profile.Id);
                        TempData["SuccessMessage"] = "Đã cập nhật tin tuyển dụng và gửi quản trị viên kiểm duyệt.";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = "Đã lưu thay đổi tin tuyển dụng.";
                    }

                    return RedirectToAction(nameof(Details), new { id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                    await PopulateFormLookupsAsync(model);
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /EmployerJobs/SubmitForReview/{id}
        // Cách chạy: service kiểm tra tin đủ nội dung rồi chuyển sang Chờ duyệt.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitForReview(Guid id)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                try
                {
                    await _jobPostingService.SubmitForReviewAsync(id, ctx.Profile.Id);
                    TempData["SuccessMessage"] = "Đã gửi tin tuyển dụng cho quản trị viên kiểm duyệt.";
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = ex.Message;
                }

                return RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /EmployerJobs/Close/{id}
        // Cách chạy: service đóng tin đang đăng; returnTo quyết định quay về trang chi tiết hay danh sách.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(Guid id, string? returnTo = null)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                try
                {
                    await _jobPostingService.CloseAsync(id, ctx.Profile.Id);
                    TempData["SuccessMessage"] = "Đã đóng tin tuyển dụng. Ứng viên sẽ không thể nộp hồ sơ mới vào tin này.";
                }
                catch (Exception ex)
                {
                    TempData["ErrorMessage"] = ex.Message;
                }

                if (string.Equals(returnTo, "details", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction(nameof(Details), new { id });
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /EmployerJobs/Delete/{id} (Xóa mềm: gán DeletedAt)
        // Cách chạy: service đánh dấu DeletedAt, dữ liệu vẫn còn trong DB.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                EmployerContext? ctx = await GetEmployerContextAsync();
                if (ctx == null)
                {
                    return RedirectToAction("Index", "Company");
                }

                try
                {
                    await _jobPostingService.DeleteAsync(id, ctx.Profile.Id);
                    TempData["SuccessMessage"] = "Đã xóa tin tuyển dụng khỏi danh sách quản lý.";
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

        // GET: /EmployerJobs/GetWards?provinceCode=79
        // Cách chạy: JavaScript gọi khi đổi tỉnh, trả phường/xã dạng JSON.
        [HttpGet]
        public async Task<IActionResult> GetWards(int provinceCode)
        {
            try
            {
                List<Ward> wards = await _locationService.GetWardsAsync(provinceCode);
                return Json(wards.Select(w => new { code = w.Code, name = w.Name }));
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /EmployerJobs/SearchSkills?keyword=c%23
        // Cách chạy: JavaScript gọi khi gõ tên kỹ năng, trả danh sách gợi ý dạng JSON.
        [HttpGet]
        public async Task<IActionResult> SearchSkills(string? keyword)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(keyword))
                {
                    return Json(Array.Empty<object>());
                }

                List<Skill> skills = await _skillService.SearchAsync(keyword.Trim());
                return Json(skills.Select(s => new { id = s.Id, name = s.Name, category = s.Category }));
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // ===== Các hàm nội bộ hỗ trợ =====

        private sealed record EmployerContext(EmployerProfile Profile, CompanyRecruiter Membership, Company Company);

        // Tài khoản -> hồ sơ nhà tuyển dụng -> thành viên đang hoạt động -> công ty. Thiếu một bước thì trả null.
        private async Task<EmployerContext?> GetEmployerContextAsync()
        {
            try
            {
                string? rawUserId = _userManager.GetUserId(User);
                if (!Guid.TryParse(rawUserId, out Guid userId))
                {
                    return null;
                }

                EmployerProfile? profile = await _employerProfileService.GetByUserIdAsync(userId);
                if (profile == null)
                {
                    return null;
                }

                CompanyRecruiter? membership = await _companyRecruiterService.GetCurrentMembershipAsync(profile.Id);
                if (membership == null || membership.JoinStatus != RecruiterJoinStatuses.Active)
                {
                    return null;
                }

                Company? company = await _companyService.GetDetailAsync(membership.CompanyId);
                if (company == null)
                {
                    return null;
                }

                return new EmployerContext(profile, membership, company);
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(GetEmployerContextAsync));
                throw;
            }
        }

        // Nạp dữ liệu cho các ô chọn của form (ngành, tỉnh, phường, tag) và chọn sẵn ngành, tỉnh nếu còn trống.
        private async Task PopulateFormLookupsAsync(EmployerJobFormViewModel model)
        {
            try
            {
                model.Industries = await _industryService.GetActiveAsync();
                model.Provinces = await _locationService.GetProvincesAsync();
                model.AvailableTags = await _recruitmentTagService.GetActiveAsync();

                if (model.IndustryId == Guid.Empty && model.Industries.Count > 0)
                {
                    model.IndustryId = model.Industries[0].Id;
                }

                if (model.ProvinceCode <= 0 && model.Provinces.Count > 0)
                {
                    Province? hcm = model.Provinces.FirstOrDefault(p => p.Code == 79);
                    model.ProvinceCode = hcm?.Code ?? model.Provinces[0].Code;
                }

                model.Wards = model.ProvinceCode > 0
                    ? await _locationService.GetWardsAsync(model.ProvinceCode)
                    : new List<Ward>();
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(PopulateFormLookupsAsync));
                throw;
            }
        }

        // Làm sạch kỹ năng và tag gửi lên: bỏ dòng trống, cắt khoảng trắng, bỏ mức thành thạo sai và tag trùng.
        private static void NormalizeSkills(EmployerJobFormViewModel model)
        {
            try
            {
                model.Skills = (model.Skills ?? new List<EmployerJobSkillInputModel>())
                    .Where(s => s.SkillId != Guid.Empty || !string.IsNullOrWhiteSpace(s.SkillName))
                    .Select(s => new EmployerJobSkillInputModel
                    {
                        SkillId = s.SkillId,
                        SkillName = s.SkillName?.Trim() ?? string.Empty,
                        IsRequired = s.IsRequired,
                        MinProficiencyLevel = s.MinProficiencyLevel is >= 1 and <= 5 ? s.MinProficiencyLevel : null
                    })
                    .ToList();

                model.SelectedTagIds = (model.SelectedTagIds ?? new List<Guid>())
                    .Where(id => id != Guid.Empty)
                    .Distinct()
                    .ToList();
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(NormalizeSkills));
                throw;
            }
        }

        // Kiểm tra các luật mà DataAnnotations không làm được; lỗi được ghi vào ModelState để hiện cạnh từng ô.
        private async Task ValidateFormAsync(EmployerJobFormViewModel model, bool hasExistingEnglish)
        {
            try
            {
                // 1. Kiểm tra mức lương theo ràng buộc DB (CK_JobPostings_SalaryOrNegotiable, CK_JobPostings_SalaryRange)
                if (model.IsSalaryNegotiable)
                {
                    model.SalaryMin = null;
                    model.SalaryMax = null;
                    model.SalaryPeriod = null;
                }
                else
                {
                    if (!model.SalaryMin.HasValue)
                    {
                        ModelState.AddModelError(nameof(model.SalaryMin), "Vui lòng nhập mức lương tối thiểu hoặc chọn 'Lương thỏa thuận'.");
                    }
                    else if (model.SalaryMin.Value < 0)
                    {
                        ModelState.AddModelError(nameof(model.SalaryMin), "Mức lương tối thiểu không được âm.");
                    }

                    if (model.SalaryMin.HasValue && model.SalaryMax.HasValue && model.SalaryMax.Value < model.SalaryMin.Value)
                    {
                        ModelState.AddModelError(nameof(model.SalaryMax), "Mức lương tối đa phải lớn hơn hoặc bằng mức lương tối thiểu.");
                    }

                    if (model.SalaryPeriod is null or < 1 or > 3)
                    {
                        model.SalaryPeriod = JobPostingOptionCodes.SalaryPerMonth;
                    }
                }

                // 2. Kiểm tra hạn nộp hồ sơ (đồng bộ múi giờ VN và kiểm tra UTC của Service)
                DateOnly todayVn = GetTodayVietnam();
                DateOnly todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);
                DateOnly minDate = todayVn > todayUtc ? todayVn : todayUtc;

                if (model.ApplicationDeadline < minDate)
                {
                    ModelState.AddModelError(nameof(model.ApplicationDeadline), $"Hạn nộp hồ sơ không được nhỏ hơn ngày hiện tại ({minDate:dd/MM/yyyy}).");
                }

                // 3. Kiểm tra Phường/Xã thuộc Tỉnh/Thành phố
                if (model.WardCode.HasValue && model.ProvinceCode > 0)
                {
                    bool wardValid = await _locationService.IsWardInProvinceAsync(model.WardCode.Value, model.ProvinceCode);
                    if (!wardValid)
                    {
                        ModelState.AddModelError(nameof(model.WardCode), "Phường / Xã đã chọn không thuộc Tỉnh / Thành phố tương ứng.");
                    }
                }

                // 4. Kiểm tra bản dịch Tiếng Anh (tùy chọn nhưng nếu đã nhập thì phải đủ 3 trường bắt buộc)
                bool hasAnyEn = HasAnyEnglishInput(model);
                if (hasAnyEn || hasExistingEnglish)
                {
                    if (string.IsNullOrWhiteSpace(model.EnTitle))
                    {
                        ModelState.AddModelError(nameof(model.EnTitle), hasExistingEnglish && !hasAnyEn
                            ? "Tin này đã có bản dịch tiếng Anh. Vui lòng giữ đầy đủ tiêu đề tiếng Anh."
                            : "Khi bổ sung bản tiếng Anh, vui lòng nhập Tiêu đề (EN).");
                    }
                    if (string.IsNullOrWhiteSpace(model.EnDescription))
                    {
                        ModelState.AddModelError(nameof(model.EnDescription), "Khi bổ sung bản tiếng Anh, vui lòng nhập Mô tả công việc (EN).");
                    }
                    if (string.IsNullOrWhiteSpace(model.EnRequirements))
                    {
                        ModelState.AddModelError(nameof(model.EnRequirements), "Khi bổ sung bản tiếng Anh, vui lòng nhập Yêu cầu ứng viên (EN).");
                    }
                }

                // 5. Kiểm tra số lượng Tag tuyển dụng (tối đa 5)
                if (model.SelectedTagIds.Count > IRecruitmentTagService.MaxTagsPerItem)
                {
                    ModelState.AddModelError(nameof(model.SelectedTagIds), $"Mỗi tin tuyển dụng chỉ được chọn tối đa {IRecruitmentTagService.MaxTagsPerItem} tag tuyển dụng.");
                }
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(ValidateFormAsync));
                throw;
            }
        }

        // Người dùng có nhập ít nhất một ô tiếng Anh hay không.
        private static bool HasAnyEnglishInput(EmployerJobFormViewModel model)
        {
            try
            {
                return !string.IsNullOrWhiteSpace(model.EnTitle)
                    || !string.IsNullOrWhiteSpace(model.EnDescription)
                    || !string.IsNullOrWhiteSpace(model.EnRequirements)
                    || !string.IsNullOrWhiteSpace(model.EnBenefits);
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(HasAnyEnglishInput));
                throw;
            }
        }

        // Chuyển dữ liệu form thành entity JobPosting; lương thỏa thuận thì bỏ trống các cột lương.
        private static JobPosting BuildPostingEntity(EmployerJobFormViewModel model)
        {
            try
            {
                return new JobPosting
                {
                    IndustryId = model.IndustryId,
                    JobType = model.JobType,
                    WorkMode = model.WorkMode,
                    ExperienceLevel = model.ExperienceLevel,
                    IsSalaryNegotiable = model.IsSalaryNegotiable,
                    SalaryMin = model.IsSalaryNegotiable ? null : model.SalaryMin,
                    SalaryMax = model.IsSalaryNegotiable ? null : model.SalaryMax,
                    SalaryPeriod = model.IsSalaryNegotiable ? null : model.SalaryPeriod,
                    Headcount = model.Headcount,
                    DurationMonths = model.DurationMonths,
                    MinAiMatchScore = model.MinAiMatchScore,
                    ProvinceCode = model.ProvinceCode,
                    WardCode = model.WardCode,
                    StreetAddress = string.IsNullOrWhiteSpace(model.StreetAddress) ? null : model.StreetAddress.Trim(),
                    ApplicationDeadline = model.ApplicationDeadline
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(BuildPostingEntity));
                throw;
            }
        }

        // Tạo entity nội dung tin theo một ngôn ngữ, cắt khoảng trắng thừa.
        private static JobPostingTranslation BuildTranslationEntity(
            string languageCode, string title, string description, string requirements, string? benefits)
        {
            try
            {
                return new JobPostingTranslation
                {
                    LanguageCode = languageCode,
                    Title = title.Trim(),
                    Description = description.Trim(),
                    Requirements = requirements.Trim(),
                    Benefits = string.IsNullOrWhiteSpace(benefits) ? null : benefits.Trim()
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(BuildTranslationEntity));
                throw;
            }
        }

        // Đồng bộ kỹ năng của tin. Cách chạy:
        // 1. Kỹ năng gõ tay chưa có trong danh mục thì tìm hoặc tạo mới.
        // 2. Gỡ kỹ năng cũ không còn chọn.
        // 3. Thêm hoặc cập nhật các kỹ năng đang chọn.
        private async Task SyncSkillsAsync(
            Guid jobPostingId,
            IEnumerable<Guid> existingSkillIds,
            List<EmployerJobSkillInputModel> desiredSkills,
            Guid employerProfileId)
        {
            try
            {
                var resolvedById = new Dictionary<Guid, EmployerJobSkillInputModel>();

                foreach (EmployerJobSkillInputModel item in desiredSkills)
                {
                    Guid skillId = item.SkillId;
                    if (skillId == Guid.Empty && !string.IsNullOrWhiteSpace(item.SkillName))
                    {
                        Skill createdOrFound = await _skillService.GetOrCreateAsync(item.SkillName, SkillCategories.Technical);
                        skillId = createdOrFound.Id;
                    }

                    if (skillId != Guid.Empty)
                    {
                        resolvedById[skillId] = item;
                    }
                }

                foreach (Guid oldSkillId in existingSkillIds)
                {
                    if (!resolvedById.ContainsKey(oldSkillId))
                    {
                        await _jobPostingService.RemoveSkillAsync(jobPostingId, oldSkillId, employerProfileId);
                    }
                }

                foreach (KeyValuePair<Guid, EmployerJobSkillInputModel> kv in resolvedById)
                {
                    await _jobPostingService.SetSkillAsync(
                        jobPostingId,
                        kv.Key,
                        kv.Value.IsRequired,
                        kv.Value.MinProficiencyLevel,
                        employerProfileId);
                }
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(SyncSkillsAsync));
                throw;
            }
        }

        // Ngày hôm nay theo giờ Việt Nam.
        private static DateOnly GetTodayVietnam()
        {
            try
            {
                return DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(GetTodayVietnam));
                throw;
            }
        }
    }
}