using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.AI;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Models.ViewModels;
using Source.Services;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers
{
    public class JobsController : Controller
    {
        private const int DefaultPageSize = 12;

        private readonly IJobPostingService _jobPostingService;
        private readonly IIndustryService _industryService;
        private readonly ILocationService _locationService;
        private readonly IRecruitmentTagService _recruitmentTagService;
        private readonly ICompanyService _companyService;
        private readonly ICVService _cvService;
        private readonly IStudentProfileService _studentProfileService;
        private readonly UserManager<User> _userManager;
        private readonly ICvMatchProfileService _cvMatchProfileService;
        private readonly ICvJobMatchService _cvJobMatchService;
        private readonly IApplicationService _applicationService;
        private readonly ILandingPageService _landingPageService;
        private readonly ILogger<JobsController> _logger;

        public JobsController(
            IJobPostingService jobPostingService,
            IIndustryService industryService,
            ILocationService locationService,
            IRecruitmentTagService recruitmentTagService,
            ICompanyService companyService,
            ICVService cvService,
            IStudentProfileService studentProfileService,
            UserManager<User> userManager,
            ICvMatchProfileService cvMatchProfileService,
            ICvJobMatchService cvJobMatchService,
            IApplicationService applicationService,
            ILandingPageService landingPageService,
            ILogger<JobsController> logger)
        {
            _cvJobMatchService = cvJobMatchService;
            _applicationService = applicationService;
            _landingPageService = landingPageService;
            _logger = logger;
            _cvMatchProfileService = cvMatchProfileService;
            _cvService = cvService;
            _studentProfileService = studentProfileService;
            _userManager = userManager;
            _jobPostingService = jobPostingService;
            _industryService = industryService;
            _locationService = locationService;
            _recruitmentTagService = recruitmentTagService;
            _companyService = companyService;
        }

        // GET: /Jobs?q=...&industryId=...&provinceCode=...&jobType=...&workMode=...&tagId=...&matchCv=true&cvRegion=false&cvExp=false&sortBy=...&lang=...&page=1
        // Trang tìm việc. Cách chạy:
        // 1. Chuẩn hóa tham số trên URL; giá trị sai thì bỏ qua thay vì báo lỗi.
        // 2. Sinh viên bật "Phù hợp với CV" thì thêm tiêu chí lấy từ CV mặc định.
        // 3. Tìm và phân trang trong DB, rồi dựng thẻ việc làm để hiển thị.
        [HttpGet]
        public async Task<IActionResult> Index(
            string? q = null,
            string? area = null,
            Guid? industryId = null,
            int? provinceCode = null,
            byte? jobType = null,
            byte? workMode = null,
            Guid? tagId = null,
            bool matchCv = false,
            bool? cvRegion = null,     // các tiêu chí phụ của lọc theo CV; không truyền = bật
            bool? cvExp = null,
            string? sortBy = null,
            string? lang = null,
            int page = 1)
        {
            try
            {
                string normalizedLang = JobPostingLocalizationHelper.NormalizeLanguage(lang);

                // Dữ liệu CV mặc định (chỉ với sinh viên đã đăng nhập) cho bộ lọc "Phù hợp với CV".
                bool isStudent = User.Identity?.IsAuthenticated == true && User.IsInRole(AppRoles.Student);
                CvMatchProfile? cvData = isStudent ? await LoadCvMatchProfileAsync() : null;
                matchCv = matchCv && cvData != null;
                bool useRegion = cvRegion != false && cvData?.ProvinceCode != null;
                bool useExperience = cvExp != false;

                // Đang lọc theo CV thì mặc định sắp "phù hợp nhất"; tắt lọc thì không cho sắp theo độ phù hợp.
                string normalizedSort = NormalizeSort(sortBy ?? (matchCv ? "match" : "newest"));
                if (normalizedSort == "match" && !matchCv)
                {
                    normalizedSort = "newest";
                }

                // Tương thích sẵn với ô tìm kiếm nhanh trên Trang chủ (area = mã tỉnh | remote; hcm, hn là liên kết cũ)
                if (!string.IsNullOrWhiteSpace(area))
                {
                    string areaCode = area.Trim().ToLowerInvariant();
                    if (!provinceCode.HasValue && areaCode == "hcm")
                    {
                        provinceCode = 79; // Thành phố Hồ Chí Minh
                    }
                    else if (!provinceCode.HasValue && areaCode == "hn")
                    {
                        provinceCode = 1;  // Thành phố Hà Nội
                    }
                    else if (!workMode.HasValue && areaCode == "remote")
                    {
                        workMode = WorkModes.Remote;
                    }
                    else if (!provinceCode.HasValue && int.TryParse(areaCode, out int areaProvince))
                    {
                        provinceCode = areaProvince; // Trang chủ gửi mã tỉnh
                    }
                }

                if (jobType is < 1 or > 3)
                {
                    jobType = null;
                }
                if (workMode is < 1 or > 3)
                {
                    workMode = null;
                }
                if (page < 1)
                {
                    page = 1;
                }

                Guid[]? tagFilter = tagId.HasValue && tagId.Value != Guid.Empty
                    ? new[] { tagId.Value }
                    : null;

                var (postings, totalCount) = await _jobPostingService.SearchPagedAsync(
                    q,
                    industryId,
                    provinceCode,
                    jobType,
                    workMode,
                    normalizedSort,
                    page,
                    DefaultPageSize,
                    tagFilter,
                    matchCv ? cvData!.ToCriteria(useRegion, useExperience) : null);

                int totalPages = totalCount <= 0 ? 1 : (int)Math.Ceiling(totalCount / (double)DefaultPageSize);
                int currentPage = Math.Clamp(page, 1, totalPages);

                List<Industry> industries = await _industryService.GetActiveAsync();
                List<Province> provinces = await _locationService.GetProvincesAsync();
                List<RecruitmentTag> tags = await _recruitmentTagService.GetActiveAsync();

                List<PublicJobCardViewModel> cards = postings
                    .Select(p => PublicJobCardViewModel.From(p, normalizedLang, matchCv ? CvMatchInfo.From(p, cvData!) : null))
                    .ToList();

                bool isPlainList = string.IsNullOrWhiteSpace(q) && !industryId.HasValue && !provinceCode.HasValue
                    && !jobType.HasValue && !workMode.HasValue && tagFilter == null && !matchCv && currentPage == 1;

                var viewModel = new PublicJobIndexViewModel
                {
                    Keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
                    IndustryId = industryId,
                    ProvinceCode = provinceCode,
                    JobType = jobType,
                    WorkMode = workMode,
                    TagId = tagId,
                    MatchCv = matchCv,
                    IsStudent = isStudent,
                    CvProfile = cvData,
                    CvUseRegion = useRegion,
                    CvUseExperience = useExperience,
                    SortBy = normalizedSort,
                    Language = normalizedLang,
                    CurrentPage = currentPage,
                    PageSize = DefaultPageSize,
                    TotalCount = totalCount,
                    Jobs = cards,
                    Industries = industries,
                    Provinces = provinces,
                    Tags = tags,
                    Topics = isPlainList && normalizedLang == LanguageCodes.Vietnamese ? await _landingPageService.GetTopicsAsync() : null
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // GET: /Jobs/Details/{id}?lang=vi|en
        // Trang chi tiết tin. Cách chạy:
        // 1. Chỉ mở tin đã từng được duyệt; tin nháp / chờ duyệt / bị từ chối trả 404.
        // 2. Tin còn mở thì cộng lượt xem.
        // 3. Lấy công ty, tag, điểm phù hợp của CV và đơn đã nộp (nếu là sinh viên).
        [HttpGet]
        public async Task<IActionResult> Details(Guid id, string? lang = null, Guid? cvId = null)
        {
            try
            {
                if (id == Guid.Empty)
                {
                    return NotFound();
                }

                JobPosting? posting = await _jobPostingService.GetDetailAsync(id);
                if (posting == null)
                {
                    return NotFound();
                }

                // Chỉ cho phép xem công khai các tin đã từng được duyệt đăng (Published, Closed, Expired).
                // Chặn tuyệt đối tin Nháp (Draft), Chờ duyệt (PendingReview) và Bị từ chối (Rejected).
                bool isPubliclyViewableStatus = posting.Status == JobPostingStatuses.Published
                    || posting.Status == JobPostingStatuses.Closed
                    || posting.Status == JobPostingStatuses.Expired;

                if (!isPubliclyViewableStatus)
                {
                    return NotFound();
                }

                string normalizedLang = JobPostingLocalizationHelper.NormalizeLanguage(lang);
                DateOnly todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);
                bool isOpen = posting.Status == JobPostingStatuses.Published && posting.ApplicationDeadline >= todayUtc;

                // Tăng lượt xem khi tin đang mở tuyển dụng
                if (isOpen)
                {
                    try
                    {
                        await _jobPostingService.IncreaseViewCountAsync(id);
                        posting.ViewCount += 1;
                    }
                    catch
                    {
                        // Bỏ qua nếu có xung đột cập nhật đồng thời (RowVersion) để không làm gián đoạn trải nghiệm xem tin.
                    }
                }

                // Lấy đầy đủ thông tin công ty (kèm ngành, tỉnh, phường)
                Company company = await _companyService.GetDetailAsync(posting.CompanyId) ?? posting.Company;
                ResolvedJobPostingContent content = JobPostingLocalizationHelper.ResolveContent(posting, normalizedLang);
                List<RecruitmentTag> tags = await _recruitmentTagService.GetByJobPostingAsync(posting.Id);

                string? closedBannerMessage = null;
                if (!isOpen)
                {
                    byte effectiveReason = posting.ClosedReason
                        ?? (posting.ApplicationDeadline < todayUtc
                            ? JobPostingClosedReasons.DeadlinePassed
                            : JobPostingClosedReasons.Manual);

                    string reasonText = JobPostingLocalizationHelper.GetClosedReasonLabel(effectiveReason, normalizedLang);
                    closedBannerMessage = normalizedLang == LanguageCodes.English
                        ? $"This job posting is no longer accepting applications ({reasonText})."
                        : $"Tin tuyển dụng này đã ngừng nhận hồ sơ ({reasonText}).";
                }

                string companyDisplayName = normalizedLang == LanguageCodes.English && !string.IsNullOrWhiteSpace(company.NameEn)
                    ? company.NameEn
                    : company.NameVi;

                StudentProfile? student = User.IsInRole(AppRoles.Student)
                    && Guid.TryParse(_userManager.GetUserId(User), out Guid studentUserId)
                    ? await _studentProfileService.GetByUserIdAsync(studentUserId)
                    : null;
                Application? application = student is null
                    ? null
                    : await _applicationService.GetForPostingAsync(student.Id, id);

                var viewModel = new PublicJobDetailViewModel
                {
                    Posting = posting,
                    Company = company,
                    Content = content,
                    Tags = tags,
                    IsOpenForApplications = isOpen,
                    ClosedBannerMessage = closedBannerMessage,
                    CompanyInitials = PublicJobDetailViewModel.BuildInitials(company.ShortName ?? companyDisplayName),
                    CompanyDisplayName = companyDisplayName,
                    CompanyIndustryName = JobPostingLocalizationHelper.GetIndustryName(company.Industry, normalizedLang),
                    CompanySizeLabel = PublicJobDetailViewModel.GetCompanySizeLabel(company.CompanySize, normalizedLang),
                    CompanyAddressDisplay = FormatAddress(company.StreetAddress, company.WardCodeNavigation?.Name, company.ProvinceCodeNavigation?.Name),
                    JobAddressDisplay = FormatAddress(posting.StreetAddress, posting.WardCodeNavigation?.Name, posting.ProvinceCodeNavigation?.Name),
                    CvMatch = await BuildCvMatchViewModelAsync(posting, tags, cvId, student),
                    ApplicationId = application?.Id
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /Jobs/AiMatch/{id} (AI so sánh CV của sinh viên với tin, lưu kết quả rồi quay lại trang chi tiết)
        // Cách chạy: lấy hồ sơ sinh viên -> service gọi AI chấm điểm và lưu -> quay lại đúng khối so sánh CV trên trang tin.
        [HttpPost]
        [Authorize(Roles = AppRoles.Student)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AiMatch(Guid id, Guid cvId, string? lang = null, CancellationToken cancellationToken = default)
        {
            try
            {
                StudentProfile? profile = Guid.TryParse(_userManager.GetUserId(User), out Guid userId)
                    ? await _studentProfileService.GetByUserIdAsync(userId)
                    : null;
                if (profile == null)
                {
                    return Challenge();
                }

                try
                {
                    CvJobMatchSnapshot snapshot = await _cvJobMatchService.AnalyzeAsync(profile, cvId, id, cancellationToken);
                    TempData["CvMatchSuccess"] = $"AI đã đánh giá xong: CV phù hợp {snapshot.Detail.Score}% với tin này.";
                }
                catch (KeyNotFoundException ex)
                {
                    TempData["CvMatchError"] = ex.Message;
                }
                catch (Exception ex) when (ex is InvalidOperationException or CvAiAnalysisException)
                {
                    TempData["CvMatchError"] = ex.Message;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi AI so sánh CV {CvId} với tin {JobPostingId}", cvId, id);
                    TempData["CvMatchError"] = "Đã xảy ra lỗi khi so sánh CV, vui lòng thử lại.";
                }

                string? langValue = JobPostingLocalizationHelper.NormalizeLanguage(lang) == LanguageCodes.English ? LanguageCodes.English : null;
                return RedirectToAction(nameof(Details), "Jobs", new { id, cvId, lang = langValue }, "cv-match");
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // Dữ liệu khối so sánh CV: chỉ sinh viên đăng nhập mới có CV để so sánh.
        private async Task<JobCvMatchViewModel> BuildCvMatchViewModelAsync(JobPosting posting, List<RecruitmentTag> postingTags, Guid? cvId, StudentProfile? profile)
        {
            try
            {
                bool isAuthenticated = User.Identity?.IsAuthenticated == true;
                bool isStudent = isAuthenticated && User.IsInRole(AppRoles.Student);
                if (!isStudent)
                {
                    return new JobCvMatchViewModel { IsAuthenticated = isAuthenticated, IsStudent = false };
                }

                if (profile == null)
                {
                    return new JobCvMatchViewModel { IsAuthenticated = true, IsStudent = true };
                }

                List<CV> cvs = await _cvService.GetByStudentAsync(profile.Id);
                CV? selected = cvs.FirstOrDefault(cv => cv.Id == cvId)
                    ?? cvs.FirstOrDefault(cv => cv.IsDefault)
                    ?? cvs.FirstOrDefault();

                CvJobMatchSnapshot? latest = selected == null ? null : await _cvJobMatchService.GetLatestAsync(selected.Id, posting.Id);
                bool isStale = latest != null && CvJobMatchRules.IsStale(latest.Result, posting, selected!);

                // Luật tag (giống bước kiểm tra khi nộp): tin có tag thì CV phải có ít nhất một tag trùng.
                Dictionary<Guid, bool> tagMatches = new Dictionary<Guid, bool>();
                if (postingTags.Count > 0 && cvs.Count > 0)
                {
                    HashSet<Guid> postingTagIds = postingTags.Select(tag => tag.Id).ToHashSet();
                    Dictionary<Guid, List<RecruitmentTag>> cvTags = await _recruitmentTagService.GetByCVsAsync(cvs.Select(cv => cv.Id).ToList());
                    foreach (CV cv in cvs)
                    {
                        tagMatches[cv.Id] = cvTags.TryGetValue(cv.Id, out List<RecruitmentTag>? tagsOfCv)
                            && tagsOfCv.Any(tag => postingTagIds.Contains(tag.Id));
                    }
                }

                return new JobCvMatchViewModel
                {
                    IsAuthenticated = true,
                    IsStudent = true,
                    AllowAIProcessing = profile.AllowAIProcessing,
                    Cvs = cvs,
                    SelectedCv = selected,
                    Latest = latest,
                    IsStale = isStale,
                    MinAiMatchScore = posting.MinAiMatchScore,
                    ApplyGates = await _cvJobMatchService.GetApplyGatesAsync(posting, cvs),
                    TagMatches = tagMatches
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(BuildCvMatchViewModelAsync));
                throw;
            }
        }

        // Hồ sơ lọc theo CV mặc định của sinh viên đang đăng nhập; null nếu chưa có hồ sơ hoặc chưa có CV.
        private async Task<CvMatchProfile?> LoadCvMatchProfileAsync()
        {
            try
            {
                if (!Guid.TryParse(_userManager.GetUserId(User), out Guid userId))
                {
                    return null;
                }

                StudentProfile? profile = await _studentProfileService.GetByUserIdAsync(userId);
                return profile == null ? null : await _cvMatchProfileService.BuildAsync(profile);
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(LoadCvMatchProfileAsync));
                throw;
            }
        }

        // Chỉ nhận các kiểu sắp xếp hợp lệ; giá trị lạ dùng "mới nhất".
        private static string NormalizeSort(string? sortBy)
        {
            try
            {
                return (sortBy ?? "newest").Trim().ToLowerInvariant() switch
                {
                    "match" => "match",
                    "deadline" => "deadline",
                    "salary" => "salary",
                    _ => "newest"
                };
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(NormalizeSort));
                throw;
            }
        }

        // Ghép số nhà, phường, tỉnh thành một dòng, bỏ phần trống.
        private static string FormatAddress(string? street, string? wardName, string? provinceName)
        {
            try
            {
                var parts = new List<string>(3);
                if (!string.IsNullOrWhiteSpace(street))
                {
                    parts.Add(street.Trim());
                }
                if (!string.IsNullOrWhiteSpace(wardName))
                {
                    parts.Add(wardName);
                }
                if (!string.IsNullOrWhiteSpace(provinceName))
                {
                    parts.Add(provinceName);
                }

                return parts.Count > 0 ? string.Join(", ", parts) : "—";
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(FormatAddress));
                throw;
            }
        }
    }
}
