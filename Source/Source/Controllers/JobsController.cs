using Microsoft.AspNetCore.Mvc;
using Source.Constants;
using Source.Models.Entities;
using Source.Models.ViewModels;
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

        public JobsController(
            IJobPostingService jobPostingService,
            IIndustryService industryService,
            ILocationService locationService,
            IRecruitmentTagService recruitmentTagService,
            ICompanyService companyService)
        {
            _jobPostingService = jobPostingService;
            _industryService = industryService;
            _locationService = locationService;
            _recruitmentTagService = recruitmentTagService;
            _companyService = companyService;
        }

        // GET: /Jobs?q=...&industryId=...&provinceCode=...&jobType=...&workMode=...&tagId=...&sortBy=...&lang=...&page=1
        [HttpGet]
        public async Task<IActionResult> Index(
            string? q = null,
            string? area = null,
            Guid? industryId = null,
            int? provinceCode = null,
            byte? jobType = null,
            byte? workMode = null,
            Guid? tagId = null,
            string? sortBy = "newest",
            string? lang = null,
            int page = 1)
        {
            string normalizedLang = JobPostingLocalizationHelper.NormalizeLanguage(lang);
            string normalizedSort = NormalizeSort(sortBy);

            // Tương thích sẵn với ô tìm kiếm nhanh trên Trang chủ (area = hcm | hn | remote)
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
                tagFilter);

            int totalPages = totalCount <= 0 ? 1 : (int)Math.Ceiling(totalCount / (double)DefaultPageSize);
            int currentPage = Math.Clamp(page, 1, totalPages);

            List<Industry> industries = await _industryService.GetActiveAsync();
            List<Province> provinces = await _locationService.GetProvincesAsync();
            List<RecruitmentTag> tags = await _recruitmentTagService.GetActiveAsync();

            var cards = postings.Select(p =>
            {
                ResolvedJobPostingContent content = JobPostingLocalizationHelper.ResolveContent(p, normalizedLang);
                string companyName = normalizedLang == LanguageCodes.English && !string.IsNullOrWhiteSpace(p.Company?.NameEn)
                    ? p.Company.NameEn
                    : (p.Company?.NameVi ?? "Doanh nghiệp");

                List<string> orderedSkills = p.JobPostingSkills
                    .Where(js => js.Skill != null && js.Skill.IsActive)
                    .OrderByDescending(js => js.IsRequired)
                    .ThenBy(js => js.Skill.Name)
                    .Select(js => js.Skill.Name)
                    .ToList();

                const int maxVisibleSkills = 3;
                return new PublicJobCardViewModel
                {
                    Id = p.Id,
                    CompanyId = p.CompanyId,
                    Title = content.Title,
                    CompanyName = companyName,
                    CompanyInitials = PublicJobDetailViewModel.BuildInitials(p.Company?.ShortName ?? companyName),
                    CompanyLogoUrl = p.Company?.LogoUrl,
                    IndustryName = JobPostingLocalizationHelper.GetIndustryName(p.Industry, normalizedLang),
                    ProvinceName = p.ProvinceCodeNavigation?.Name ?? "—",
                    JobTypeLabel = JobPostingLocalizationHelper.GetJobTypeLabel(p.JobType, normalizedLang),
                    WorkModeLabel = JobPostingLocalizationHelper.GetWorkModeLabel(p.WorkMode, normalizedLang),
                    SalaryDisplay = JobPostingLocalizationHelper.FormatSalary(p, normalizedLang),
                    ApplicationDeadline = p.ApplicationDeadline,
                    PublishedAt = p.PublishedAt,
                    HasEnglishTranslation = content.HasEnglish,
                    HighlightSkills = orderedSkills.Take(maxVisibleSkills).ToList(),
                    ExtraSkillCount = Math.Max(0, orderedSkills.Count - maxVisibleSkills)
                };
            }).ToList();

            var viewModel = new PublicJobIndexViewModel
            {
                Keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
                IndustryId = industryId,
                ProvinceCode = provinceCode,
                JobType = jobType,
                WorkMode = workMode,
                TagId = tagId,
                SortBy = normalizedSort,
                Language = normalizedLang,
                CurrentPage = currentPage,
                PageSize = DefaultPageSize,
                TotalCount = totalCount,
                Jobs = cards,
                Industries = industries,
                Provinces = provinces,
                Tags = tags
            };

            return View(viewModel);
        }

        // GET: /Jobs/Details/{id}?lang=vi|en
        [HttpGet]
        public async Task<IActionResult> Details(Guid id, string? lang = null)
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
                JobAddressDisplay = FormatAddress(posting.StreetAddress, posting.WardCodeNavigation?.Name, posting.ProvinceCodeNavigation?.Name)
            };

            return View(viewModel);
        }

        private static string NormalizeSort(string? sortBy)
        {
            return (sortBy ?? "newest").Trim().ToLowerInvariant() switch
            {
                "deadline" => "deadline",
                "salary" => "salary",
                _ => "newest"
            };
        }

        private static string FormatAddress(string? street, string? wardName, string? provinceName)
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
    }
}