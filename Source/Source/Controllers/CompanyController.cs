using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Source.Data;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers
{
    [Authorize(Policy = "EmployerOnly")]
    public class CompanyController : Controller
    {
        private readonly ICompanyService _companyService;
        private readonly ICompanyRecruiterService _companyRecruiterService;
        private readonly IEmployerProfileService _employerProfileService;
        private readonly IIndustryService _industryService;
        private readonly ILocationService _locationService;
        private readonly IFileStorageService _fileStorageService;
        private readonly UserManager<User> _userManager;
        private readonly AppDbContext _dbContext;
        private readonly IWebHostEnvironment _env;

        public CompanyController(
            ICompanyService companyService,
            ICompanyRecruiterService companyRecruiterService,
            IEmployerProfileService employerProfileService,
            IIndustryService industryService,
            ILocationService locationService,
            IFileStorageService fileStorageService,
            UserManager<User> userManager,
            AppDbContext dbContext,
            IWebHostEnvironment env)
        {
            _companyService = companyService;
            _companyRecruiterService = companyRecruiterService;
            _employerProfileService = employerProfileService;
            _industryService = industryService;
            _locationService = locationService;
            _fileStorageService = fileStorageService;
            _userManager = userManager;
            _dbContext = dbContext;
            _env = env;
        }

        // GET: /Company?taxId=...&mode=onboarding
        // Cách chạy:
        // 1. Lấy hồ sơ nhà tuyển dụng và công ty đang tham gia.
        // 2. Chưa có công ty: hiện ô tìm theo mã số thuế và form đăng ký công ty mới.
        // 3. Đã có công ty: hiện hồ sơ, lịch sử xác minh, thành viên; chủ công ty thấy thêm yêu cầu gia nhập.
        [HttpGet]
        public async Task<IActionResult> Index(string? taxId = null, string? mode = null)
        {
            try
            {
                EmployerProfile? employerProfile = await GetCurrentEmployerProfileAsync(mode);
                if (employerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                CompanyRecruiter? membership = await _companyRecruiterService.GetCurrentMembershipAsync(employerProfile.Id);
                List<Industry> industries = await _industryService.GetActiveAsync();
                List<Province> provinces = await _locationService.GetProvincesAsync();

                var viewModel = new CompanyManageViewModel
                {
                    EmployerProfile = employerProfile,
                    CurrentMembership = membership,
                    Industries = industries,
                    Provinces = provinces,
                    SearchTaxId = taxId?.Trim()
                };

                // Trường hợp 1: Nhà tuyển dụng CHƯA thuộc công ty nào (tìm theo MST hoặc đăng ký công ty mới)
                if (membership == null)
                {
                    if (!string.IsNullOrWhiteSpace(taxId))
                    {
                        viewModel.HasSearchedTaxId = true;
                        string normalizedTax = taxId.Trim();
                        viewModel.FoundCompany = await _dbContext.Companies
                            .Include(c => c.Industry)
                            .Include(c => c.ProvinceCodeNavigation)
                            .FirstOrDefaultAsync(c => c.TaxIdentificationNumber == normalizedTax && c.DeletedAt == null);
                    }

                    int defaultProvinceCode = provinces.FirstOrDefault()?.Code ?? 79;
                    viewModel.CompanyForm = new CompanyFormInputModel
                    {
                        IndustryId = industries.FirstOrDefault()?.Id ?? Guid.Empty,
                        ProvinceCode = defaultProvinceCode,
                        CompanySize = 2
                    };
                    viewModel.Wards = await _locationService.GetWardsAsync(defaultProvinceCode);

                    return View(viewModel);
                }

                // Trường hợp 2: Nhà tuyển dụng ĐÃ gửi yêu cầu gia nhập hoặc ĐÃ là thành viên công ty
                Company? company = await _companyService.GetDetailAsync(membership.CompanyId);
                viewModel.Company = company;

                if (company != null)
                {
                    viewModel.Wards = await _locationService.GetWardsAsync(company.ProvinceCode);
                    viewModel.VerificationHistory = await _companyService.GetVerificationHistoryAsync(company.Id);
                    viewModel.ActiveMembers = await _companyRecruiterService.GetMembersAsync(company.Id);

                    if (membership.IsOwner && membership.JoinStatus == 1)
                    {
                        viewModel.PendingRequests = await _companyRecruiterService.GetPendingRequestsAsync(company.Id);
                    }

                    viewModel.CompanyForm = new CompanyFormInputModel
                    {
                        Id = company.Id,
                        NameVi = company.NameVi,
                        NameEn = company.NameEn,
                        ShortName = company.ShortName,
                        TaxIdentificationNumber = company.TaxIdentificationNumber,
                        IndustryId = company.IndustryId,
                        CompanySize = company.CompanySize,
                        Email = company.Email,
                        PhoneNumber = company.PhoneNumber,
                        Website = company.Website,
                        Description = company.Description,
                        ProvinceCode = company.ProvinceCode,
                        WardCode = company.WardCode,
                        StreetAddress = company.StreetAddress,
                        CurrentLogoUrl = company.LogoUrl
                    };
                }

                return View(viewModel);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // POST: /Company/RequestJoin (Xin gia nhập công ty có sẵn theo MST)
        // Cách chạy: tạo yêu cầu gia nhập ở trạng thái chờ chủ công ty duyệt.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestJoin(Guid companyId)
        {
            try
            {
                EmployerProfile? employerProfile = await GetCurrentEmployerProfileAsync();
                if (employerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                try
                {
                    await _companyRecruiterService.RequestToJoinAsync(companyId, employerProfile.Id);
                    TempData["SuccessMessage"] = "Đã gửi yêu cầu gia nhập công ty. Vui lòng chờ chủ công ty phê duyệt.";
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

        // POST: /Company/Create (Đăng ký tạo công ty mới và trở thành chủ sở hữu)
        // Cách chạy: tải logo lên Cloudinary -> tạo công ty chờ Admin xác minh.
        // Lưu DB lỗi thì xóa logo vừa tải để không để lại tệp thừa.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "CompanyForm")] CompanyFormInputModel model)
        {
            try
            {
                EmployerProfile? employerProfile = await GetCurrentEmployerProfileAsync();
                if (employerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                string? uploadedLogoUrl = null;
                try
                {
                    if (model.LogoFile != null && model.LogoFile.Length > 0)
                    {
                        uploadedLogoUrl = await _fileStorageService.UploadLogoAsync(model.LogoFile);
                    }

                    var companyEntity = new Company
                    {
                        NameVi = model.NameVi?.Trim() ?? string.Empty,
                        NameEn = string.IsNullOrWhiteSpace(model.NameEn) ? null : model.NameEn.Trim(),
                        ShortName = string.IsNullOrWhiteSpace(model.ShortName) ? null : model.ShortName.Trim(),
                        TaxIdentificationNumber = model.TaxIdentificationNumber?.Trim() ?? string.Empty,
                        IndustryId = model.IndustryId,
                        CompanySize = model.CompanySize,
                        Email = model.Email?.Trim() ?? string.Empty,
                        PhoneNumber = model.PhoneNumber?.Trim() ?? string.Empty,
                        Website = string.IsNullOrWhiteSpace(model.Website) ? null : model.Website.Trim(),
                        LogoUrl = uploadedLogoUrl,
                        Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                        ProvinceCode = model.ProvinceCode,
                        WardCode = model.WardCode,
                        StreetAddress = string.IsNullOrWhiteSpace(model.StreetAddress) ? null : model.StreetAddress.Trim()
                    };

                    await _companyService.RegisterAsync(companyEntity, employerProfile.UserId);
                    TempData["SuccessMessage"] = "Đã đăng ký công ty thành công. Hồ sơ đang chờ quản trị viên xác minh.";
                }
                catch (Exception ex)
                {
                    if (!string.IsNullOrWhiteSpace(uploadedLogoUrl))
                    {
                        await _fileStorageService.DeleteFileAsync(uploadedLogoUrl);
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

        // POST: /Company/Update (Cập nhật thông tin công ty & Logo trên Cloudinary)
        // Cách chạy: kiểm tra công ty tồn tại -> tải logo mới (nếu có) -> lưu thông tin -> xóa logo cũ.
        // Mã số thuế luôn giữ giá trị trong DB. Lưu lỗi thì xóa logo mới vừa tải.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update([Bind(Prefix = "CompanyForm")] CompanyFormInputModel model)
        {
            try
            {
                EmployerProfile? employerProfile = await GetCurrentEmployerProfileAsync();
                if (employerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                if (!model.Id.HasValue)
                {
                    TempData["ErrorMessage"] = "Không xác định được công ty cần cập nhật.";
                    return RedirectToAction(nameof(Index));
                }

                Company? existingCompany = await _companyService.GetDetailAsync(model.Id.Value);
                if (existingCompany == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin công ty.";
                    return RedirectToAction(nameof(Index));
                }

                string? oldLogoUrl = existingCompany.LogoUrl;
                string? newLogoUrl = null;

                try
                {
                    if (model.LogoFile != null && model.LogoFile.Length > 0)
                    {
                        newLogoUrl = await _fileStorageService.UploadLogoAsync(model.LogoFile);
                    }

                    var updatedEntity = new Company
                    {
                        NameVi = model.NameVi?.Trim() ?? string.Empty,
                        NameEn = string.IsNullOrWhiteSpace(model.NameEn) ? null : model.NameEn.Trim(),
                        ShortName = string.IsNullOrWhiteSpace(model.ShortName) ? null : model.ShortName.Trim(),
                        TaxIdentificationNumber = existingCompany.TaxIdentificationNumber,
                        IndustryId = model.IndustryId,
                        CompanySize = model.CompanySize,
                        Email = model.Email?.Trim() ?? string.Empty,
                        PhoneNumber = model.PhoneNumber?.Trim() ?? string.Empty,
                        Website = string.IsNullOrWhiteSpace(model.Website) ? null : model.Website.Trim(),
                        LogoUrl = newLogoUrl ?? oldLogoUrl,
                        Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                        ProvinceCode = model.ProvinceCode,
                        WardCode = model.WardCode,
                        StreetAddress = string.IsNullOrWhiteSpace(model.StreetAddress) ? null : model.StreetAddress.Trim()
                    };

                    await _companyService.UpdateAsync(existingCompany.Id, updatedEntity, employerProfile.Id);

                    // Xóa logo cũ trên Cloudinary nếu vừa thay logo mới thành công
                    if (!string.IsNullOrWhiteSpace(newLogoUrl) && !string.IsNullOrWhiteSpace(oldLogoUrl))
                    {
                        await _fileStorageService.DeleteFileAsync(oldLogoUrl);
                    }

                    TempData["SuccessMessage"] = "Đã cập nhật hồ sơ công ty thành công.";
                }
                catch (Exception ex)
                {
                    if (!string.IsNullOrWhiteSpace(newLogoUrl))
                    {
                        await _fileStorageService.DeleteFileAsync(newLogoUrl);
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

        // POST: /Company/Resubmit (Gửi lại yêu cầu xác minh sau khi bị Admin từ chối)
        // Cách chạy: service tạo lượt xác minh mới và đưa công ty về trạng thái chờ duyệt.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resubmit(Guid companyId, string? documentUrl)
        {
            try
            {
                await _companyService.ResubmitAsync(companyId, string.IsNullOrWhiteSpace(documentUrl) ? null : documentUrl.Trim());
                TempData["SuccessMessage"] = "Đã gửi lại hồ sơ xác minh công ty cho quản trị viên.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Company/ApproveMember (Chủ công ty duyệt yêu cầu xin gia nhập)
        // Cách chạy: service kiểm tra người gọi là chủ công ty rồi chuyển yêu cầu thành thành viên.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveMember(Guid recruiterId)
        {
            try
            {
                EmployerProfile? ownerProfile = await GetCurrentEmployerProfileAsync();
                if (ownerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                try
                {
                    await _companyRecruiterService.ApproveRequestAsync(recruiterId, ownerProfile.Id);
                    TempData["SuccessMessage"] = "Đã phê duyệt nhà tuyển dụng gia nhập công ty.";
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

        // POST: /Company/RejectMember (Chủ công ty từ chối yêu cầu xin gia nhập)
        // Cách chạy: service kiểm tra người gọi là chủ công ty rồi đánh dấu yêu cầu bị từ chối.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectMember(Guid recruiterId)
        {
            try
            {
                EmployerProfile? ownerProfile = await GetCurrentEmployerProfileAsync();
                if (ownerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                try
                {
                    await _companyRecruiterService.RejectRequestAsync(recruiterId, ownerProfile.Id);
                    TempData["SuccessMessage"] = "Đã từ chối yêu cầu xin gia nhập công ty.";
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

        // POST: /Company/RemoveMember (Chủ công ty mời thành viên rời khỏi công ty)
        // Cách chạy: service kiểm tra người gọi là chủ công ty rồi gỡ thành viên.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMember(Guid recruiterId)
        {
            try
            {
                EmployerProfile? ownerProfile = await GetCurrentEmployerProfileAsync();
                if (ownerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                try
                {
                    await _companyRecruiterService.RemoveMemberAsync(recruiterId, ownerProfile.Id);
                    TempData["SuccessMessage"] = "Đã gỡ thành viên khỏi công ty.";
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

        // POST: /Company/LeaveCompany (Thành viên tự rời công ty)
        // Cách chạy: service kiểm tra điều kiện rồi đánh dấu thành viên đã rời công ty.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LeaveCompany()
        {
            try
            {
                EmployerProfile? employerProfile = await GetCurrentEmployerProfileAsync();
                if (employerProfile == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                try
                {
                    await _companyRecruiterService.LeaveCompanyAsync(employerProfile.Id);
                    TempData["SuccessMessage"] = "Bạn đã rời khỏi công ty hiện tại.";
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

        // GET: /Company/GetWards?provinceCode=79 (Dropdown Phường/Xã động)
        // Cách chạy: JavaScript gọi khi đổi tỉnh, trả danh sách phường/xã dạng JSON.
        [HttpGet]
        public async Task<IActionResult> GetWards(int provinceCode)
        {
            try
            {
                List<Ward> wards = await _locationService.GetWardsAsync(provinceCode);
                var result = wards.Select(w => new { code = w.Code, name = w.Name });
                return Json(result);
            }
            catch (Exception ex)
            {
                return this.UnexpectedError(ex);
            }
        }

        // ===== Lấy hồ sơ nhà tuyển dụng hiện tại (hỗ trợ xem trước dữ liệu mẫu khi chưa có trang Login) =====
        // ===== Lấy hồ sơ nhà tuyển dụng hiện tại (hỗ trợ xem trước dữ liệu mẫu khi chưa có trang Login) =====
        // Cách chạy: lấy hồ sơ theo tài khoản đăng nhập, chưa có thì tạo hồ sơ tối thiểu.
        private async Task<EmployerProfile?> GetCurrentEmployerProfileAsync(string? mode = null)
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

                    EmployerProfile? profile = await _employerProfileService.GetByUserIdAsync(userId);
                    if (profile == null && User.IsInRole("Employer"))
                    {
                        User? currentUser = await _userManager.GetUserAsync(User);
                        string fallbackName = currentUser?.Email ?? "Nhà tuyển dụng";
                        profile = await _employerProfileService.CreateAsync(userId, fallbackName, null, null);
                    }

                    return profile;
                }

                // Chế độ xem trước trên môi trường Development khi nhóm trưởng chưa hoàn tất trang Đăng nhập
                if (_env.IsDevelopment())
                {
                    if (string.Equals(mode, "onboarding", StringComparison.OrdinalIgnoreCase))
                    {
                        // Lấy NTD chưa có công ty để test luồng Tìm MST / Tạo công ty mới
                        EmployerProfile? unlinked = await _dbContext.EmployerProfiles
                            .Where(ep => ep.DeletedAt == null && !_dbContext.CompanyRecruiters.Any(cr => cr.EmployerProfileId == ep.Id && (cr.JoinStatus == 0 || cr.JoinStatus == 1)))
                            .FirstOrDefaultAsync();

                        if (unlinked != null)
                        {
                            return unlinked;
                        }
                    }

                    // Mặc định ưu tiên lấy chủ sở hữu công ty từ SeedData.sql để xem đầy đủ chức năng
                    return await _dbContext.EmployerProfiles
                        .Where(ep => ep.DeletedAt == null)
                        .OrderByDescending(ep => _dbContext.CompanyRecruiters.Any(cr => cr.EmployerProfileId == ep.Id && cr.IsOwner && cr.JoinStatus == 1))
                        .ThenByDescending(ep => _dbContext.CompanyRecruiters.Any(cr => cr.EmployerProfileId == ep.Id && cr.JoinStatus == 1))
                        .FirstOrDefaultAsync();
                }

                return null;
            }
            catch (Exception ex)
            {
                ex.AddStep(nameof(GetCurrentEmployerProfileAsync));
                throw;
            }
        }
    }
}