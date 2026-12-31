using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Source.Models.Entities;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Controllers;

/// <summary>Quản lý hồ sơ, học vấn, kinh nghiệm, kỹ năng và quyền riêng tư của sinh viên đang đăng nhập.</summary>
[Authorize(Roles = "Student")]
public class StudentProfileController(
    UserManager<User> userManager,
    IStudentProfileService studentProfileService,
    ILocationService locationService,
    IUniversityService universityService,
    IMajorService majorService,
    ISkillService skillService,
    ICVService cvService,
    IFileStorageService fileStorageService,
    ILogger<StudentProfileController> logger) : Controller
{
    // Lớp dự phòng cho lỗi phát sinh ngoài các khối try/catch cụ thể trong action.
    // Cách chạy: bọc quanh mọi action của controller này; action ném lỗi chưa xử lý thì ghi log và chuyển sang trang lỗi.
    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        try
        {
            ActionExecutedContext executedContext = await next();
            if (executedContext.Exception is null || executedContext.ExceptionHandled)
            {
                return;
            }

            logger.LogError(executedContext.Exception,
                "Lỗi chưa xử lý trong trang hồ sơ sinh viên tại {RequestPath}", context.HttpContext.Request.Path);
            executedContext.ExceptionHandled = true;
            executedContext.Result = RedirectToAction("Error", "LandingPage");
            TempData["ErrorMessage"] = "Đã xảy ra lỗi khi xử lý hồ sơ. Vui lòng thử lại.";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi thực thi trang hồ sơ sinh viên tại {RequestPath}",
                context.HttpContext.Request.Path);
            TempData["ErrorMessage"] = "Đã xảy ra lỗi khi xử lý hồ sơ. Vui lòng thử lại.";
            context.Result = RedirectToAction("Error", "LandingPage");
        }
    }

    // Trang hồ sơ cá nhân: lấy hồ sơ rồi gom học vấn, kinh nghiệm, kỹ năng, CV vào một view model.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            StudentProfilePageViewModel model = await BuildPageModelAsync(profile);
            return View(model);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải hồ sơ cá nhân của sinh viên");
            TempData["ErrorMessage"] = "Không thể tải hồ sơ lúc này. Vui lòng thử lại.";
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // Mở trang quyền riêng tư với các lựa chọn đang lưu.
    [HttpGet]
    public async Task<IActionResult> Privacy()
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            return View(new StudentPrivacyViewModel
            {
                IsOpenToWork = profile.IsOpenToWork,
                ShowPhoneToEmployers = profile.ShowPhoneToEmployers,
                ShowEmailToEmployers = profile.ShowEmailToEmployers
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải cài đặt quyền riêng tư của sinh viên");
            TempData["ErrorMessage"] = "Không thể tải cài đặt lúc này. Vui lòng thử lại.";
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // Lưu lựa chọn: đang tìm việc, cho nhà tuyển dụng xem số điện thoại, email.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePrivacy(StudentPrivacyViewModel model)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            if (!ModelState.IsValid)
            {
                return View("Privacy", model);
            }

            try
            {
                await studentProfileService.UpdatePrivacyAsync(
                    profile.Id,
                    model.IsOpenToWork,
                    model.ShowPhoneToEmployers,
                    model.ShowEmailToEmployers,
                    profile.AllowAIProcessing);
                TempData["SuccessMessage"] = "Đã lưu cài đặt quyền riêng tư.";
                return RedirectToAction(nameof(Privacy));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi cập nhật quyền riêng tư hồ sơ {StudentProfileId}", profile.Id);
                ModelState.AddModelError(string.Empty, "Không thể lưu cài đặt lúc này. Vui lòng thử lại.");
                return View("Privacy", model);
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Lưu thông tin cá nhân. Cách chạy: kiểm tra tỉnh / phường khớp nhau -> lưu -> lỗi thì mở lại form với dữ liệu đã nhập.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([Bind(Prefix = "Input")] StudentProfileEditInputModel input)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            await ValidateLocationAsync(input);
            if (!ModelState.IsValid)
            {
                return View("Index", await BuildPageModelAsync(profile, input, openEditor: true));
            }

            var profileData = new StudentProfile
            {
                FullName = input.FullName,
                FamilyName = input.FamilyName,
                GivenName = input.GivenName,
                DateOfBirth = input.DateOfBirth,
                Gender = input.Gender,
                PhoneNumber = input.PhoneNumber,
                ProvinceCode = input.ProvinceCode,
                WardCode = input.WardCode,
                StreetAddress = input.StreetAddress,
                Headline = input.Headline,
                Summary = input.Summary,
                // Ảnh đại diện đổi qua UploadAvatar/RemoveAvatar, form thông tin giữ nguyên ảnh hiện tại
                AvatarUrl = profile.AvatarUrl
            };

            try
            {
                await studentProfileService.UpdateAsync(profile.Id, profileData);
                TempData["SuccessMessage"] = "Đã cập nhật thông tin cá nhân.";
                return RedirectToAction(nameof(Index));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Index", await BuildPageModelAsync(profile, input, openEditor: true));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi cập nhật hồ sơ sinh viên {StudentProfileId}", profile.Id);
                ModelState.AddModelError(string.Empty, "Không thể lưu hồ sơ lúc này. Vui lòng thử lại.");
                return View("Index", await BuildPageModelAsync(profile, input, openEditor: true));
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Đổi ảnh đại diện (tối đa 3 MB mỗi request), phần xử lý chung ở ReplaceProfileImageAsync.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> UploadAvatar(IFormFile? avatarFile)
    {
        try
        {
            return await ReplaceProfileImageAsync(avatarFile, "ảnh đại diện",
                file => fileStorageService.UploadAvatarAsync(file),
                (profileId, url) => studentProfileService.UpdateAvatarAsync(profileId, url));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Gỡ ảnh đại diện, phần xử lý chung ở RemoveProfileImageAsync.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAvatar()
    {
        try
        {
            return await RemoveProfileImageAsync("ảnh đại diện",
                profileId => studentProfileService.UpdateAvatarAsync(profileId, null));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Đổi ảnh bìa (tối đa 6 MB mỗi request), phần xử lý chung ở ReplaceProfileImageAsync.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadCover(IFormFile? coverFile)
    {
        try
        {
            return await ReplaceProfileImageAsync(coverFile, "ảnh bìa",
                file => fileStorageService.UploadCoverAsync(file),
                (profileId, url) => studentProfileService.UpdateCoverAsync(profileId, url));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Gỡ ảnh bìa, phần xử lý chung ở RemoveProfileImageAsync.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCover()
    {
        try
        {
            return await RemoveProfileImageAsync("ảnh bìa",
                profileId => studentProfileService.UpdateCoverAsync(profileId, null));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Tải ảnh mới lên Cloudinary, lưu vào hồ sơ rồi xóa ảnh cũ. Dùng cho ảnh đại diện và ảnh bìa.
    private async Task<IActionResult> ReplaceProfileImageAsync(
        IFormFile? file,
        string label,
        Func<IFormFile, Task<string>> upload,
        Func<Guid, string?, Task<string?>> saveToProfile)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            if (file is null || file.Length == 0)
            {
                TempData["ErrorMessage"] = $"Vui lòng chọn một ảnh để làm {label}.";
                return RedirectToAction(nameof(Index));
            }

            string? newUrl = null;
            try
            {
                newUrl = await upload(file);
                string? oldUrl = await saveToProfile(profile.Id, newUrl);
                await DeleteOldImageAsync(oldUrl);
                TempData["SuccessMessage"] = $"Đã cập nhật {label}.";
            }
            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi tải {Label} cho hồ sơ {StudentProfileId}", label, profile.Id);
                // Ảnh đã lên Cloudinary nhưng chưa lưu được vào hồ sơ thì xóa đi để không để lại tệp mồ côi
                if (newUrl is not null)
                {
                    await DeleteOldImageAsync(newUrl);
                }
                TempData["ErrorMessage"] = $"Không thể tải {label} lúc này. Vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(ReplaceProfileImageAsync));
            throw;
        }
    }

    // Xóa đường dẫn ảnh trong hồ sơ trước, sau đó xóa tệp trên Cloudinary.
    private async Task<IActionResult> RemoveProfileImageAsync(string label, Func<Guid, Task<string?>> clearOnProfile)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            try
            {
                string? oldUrl = await clearOnProfile(profile.Id);
                await DeleteOldImageAsync(oldUrl);
                TempData["SuccessMessage"] = $"Đã gỡ {label}.";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi gỡ {Label} của hồ sơ {StudentProfileId}", label, profile.Id);
                TempData["ErrorMessage"] = $"Không thể gỡ {label} lúc này. Vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(RemoveProfileImageAsync));
            throw;
        }
    }

    // Xóa ảnh cũ trên Cloudinary; lỗi ở bước này không làm hỏng thao tác chính nên chỉ ghi log.
    private async Task DeleteOldImageAsync(string? imageUrl)
    {
        try
        {
            await fileStorageService.DeleteFileAsync(imageUrl);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không xóa được ảnh cũ {ImageUrl}", imageUrl);
        }
    }

    // API phường/xã theo tỉnh (JSON), JavaScript gọi khi đổi tỉnh.
    [HttpGet]
    public async Task<IActionResult> GetWards(int provinceCode)
    {
        try
        {
            List<Ward> wards = await locationService.GetWardsAsync(provinceCode);
            return Json(wards.Select(ward => new { code = ward.Code, name = ward.Name }));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải danh sách phường/xã của tỉnh {ProvinceCode}", provinceCode);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Không thể tải danh sách phường/xã lúc này." });
        }
    }

    // Trang học vấn. Có id thì điền sẵn form để sửa mục đó, không có thì form trống để thêm.
    [HttpGet]
    public async Task<IActionResult> Education(Guid? id = null)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            List<StudentEducation> educations = await studentProfileService.GetEducationsAsync(profile.Id);
            StudentEducationEditInputModel input = new();
            if (id.HasValue)
            {
                StudentEducation? education = educations.FirstOrDefault(item => item.Id == id.Value);
                if (education is null)
                {
                    return NotFound();
                }

                input = ToEducationInput(education);
            }

            return View(await BuildEducationPageAsync(educations, input));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải phần học vấn của sinh viên");
            TempData["ErrorMessage"] = "Không thể tải thông tin học vấn lúc này. Vui lòng thử lại.";
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // Thêm hoặc sửa học vấn. Cách chạy: mục đang sửa phải là của mình -> kiểm tra trường, chuyên ngành -> lưu.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveEducation([Bind(Prefix = "Input")] StudentEducationEditInputModel input)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            List<StudentEducation> educations = await studentProfileService.GetEducationsAsync(profile.Id);
            StudentEducation? educationBeingEdited = input.Id.HasValue
                ? educations.FirstOrDefault(item => item.Id == input.Id.Value)
                : null;
            if (input.Id.HasValue && educationBeingEdited is null)
            {
                return NotFound();
            }

            await ValidateEducationReferencesAsync(input, educationBeingEdited);
            if (!ModelState.IsValid)
            {
                return View("Education", await BuildEducationPageAsync(educations, input));
            }

            var educationData = new StudentEducation
            {
                UniversityId = input.UniversityId!.Value,
                MajorId = input.MajorId == Guid.Empty ? null : input.MajorId,
                Degree = input.Degree,
                StartYear = input.StartYear,
                ExpectedGraduationYear = input.ExpectedGraduationYear,
                GPA = input.GPA,
                GPAScale = input.GPAScale,
                Description = input.Description
            };

            try
            {
                if (input.Id is Guid educationId)
                {
                    await studentProfileService.UpdateEducationAsync(profile.Id, educationId, educationData);
                    TempData["SuccessMessage"] = "Đã cập nhật thông tin học vấn.";
                }
                else
                {
                    await studentProfileService.AddEducationAsync(profile.Id, educationData);
                    TempData["SuccessMessage"] = "Đã thêm thông tin học vấn.";
                }

                return RedirectToAction(nameof(Education));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Education", await BuildEducationPageAsync(educations, input));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi lưu học vấn cho hồ sơ sinh viên {StudentProfileId}", profile.Id);
                ModelState.AddModelError(string.Empty, "Không thể lưu thông tin học vấn lúc này. Vui lòng thử lại.");
                return View("Education", await BuildEducationPageAsync(educations, input));
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Xóa một mục học vấn của chính sinh viên.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEducation(Guid id)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            try
            {
                await studentProfileService.DeleteEducationAsync(profile.Id, id);
                TempData["SuccessMessage"] = "Đã xóa thông tin học vấn.";
            }
            catch (KeyNotFoundException)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin học vấn cần xóa.";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi xóa học vấn {EducationId} của hồ sơ {StudentProfileId}", id, profile.Id);
                TempData["ErrorMessage"] = "Không thể xóa thông tin học vấn lúc này. Vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Education));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Trang kinh nghiệm và kỹ năng. Có id thì điền sẵn form để sửa kinh nghiệm đó.
    [HttpGet]
    public async Task<IActionResult> Experience(Guid? id = null)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            List<StudentExperience> experiences = await studentProfileService.GetExperiencesAsync(profile.Id);
            StudentExperienceEditInputModel input = new();
            if (id.HasValue)
            {
                StudentExperience? experience = experiences.FirstOrDefault(item => item.Id == id.Value);
                if (experience is null)
                {
                    return NotFound();
                }

                input = ToExperienceInput(experience);
            }

            return View(await BuildCareerPageAsync(profile.Id, experiences, input));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tải kinh nghiệm và kỹ năng của sinh viên");
            TempData["ErrorMessage"] = "Không thể tải kinh nghiệm và kỹ năng lúc này. Vui lòng thử lại.";
            return RedirectToAction("Error", "LandingPage");
        }
    }

    // Thêm hoặc sửa kinh nghiệm; mục đang sửa phải là của mình, dữ liệu sai thì hiện lại form.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExperience([Bind(Prefix = "ExperienceInput")] StudentExperienceEditInputModel input)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            List<StudentExperience> experiences = await studentProfileService.GetExperiencesAsync(profile.Id);
            if (input.Id.HasValue && experiences.All(item => item.Id != input.Id.Value))
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                return View("Experience", await BuildCareerPageAsync(profile.Id, experiences, input));
            }

            var experienceData = new StudentExperience
            {
                ExperienceType = input.ExperienceType,
                Title = input.Title,
                Organization = input.Organization,
                StartDate = input.StartDate!.Value,
                EndDate = input.EndDate,
                Description = input.Description
            };

            try
            {
                if (input.Id is Guid experienceId)
                {
                    await studentProfileService.UpdateExperienceAsync(profile.Id, experienceId, experienceData);
                    TempData["SuccessMessage"] = "Đã cập nhật kinh nghiệm.";
                }
                else
                {
                    await studentProfileService.AddExperienceAsync(profile.Id, experienceData);
                    TempData["SuccessMessage"] = "Đã thêm kinh nghiệm.";
                }

                return RedirectToAction(nameof(Experience));
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Experience", await BuildCareerPageAsync(profile.Id, experiences, input));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi lưu kinh nghiệm cho hồ sơ sinh viên {StudentProfileId}", profile.Id);
                ModelState.AddModelError(string.Empty, "Không thể lưu kinh nghiệm lúc này. Vui lòng thử lại.");
                return View("Experience", await BuildCareerPageAsync(profile.Id, experiences, input));
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Xóa một mục kinh nghiệm của chính sinh viên.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteExperience(Guid id)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            try
            {
                await studentProfileService.DeleteExperienceAsync(profile.Id, id);
                TempData["SuccessMessage"] = "Đã xóa kinh nghiệm.";
            }
            catch (KeyNotFoundException)
            {
                TempData["ErrorMessage"] = "Không tìm thấy kinh nghiệm cần xóa.";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi xóa kinh nghiệm {ExperienceId} của hồ sơ {StudentProfileId}", id, profile.Id);
                TempData["ErrorMessage"] = "Không thể xóa kinh nghiệm lúc này. Vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Experience));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // API gợi ý kỹ năng (JSON), bỏ các kỹ năng đã có trong hồ sơ.
    [HttpGet]
    public async Task<IActionResult> SearchSkills(string? term)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return Json(Array.Empty<object>());
            }

            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                return Unauthorized();
            }

            List<StudentSkill> existingSkills = await studentProfileService.GetSkillsAsync(profile.Id);
            HashSet<Guid> existingSkillIds = existingSkills.Select(item => item.SkillId).ToHashSet();
            List<Skill> matches = await skillService.SearchAsync(term.Trim());
            return Json(matches
                .Where(skill => !existingSkillIds.Contains(skill.Id))
                .Select(skill => new { id = skill.Id, name = skill.Name }));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi tìm kỹ năng theo từ khóa {SearchTerm}", term);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Không thể tìm kỹ năng lúc này." });
        }
    }

    // Thêm kỹ năng vào hồ sơ; chỉ nhận kỹ năng đang dùng và đã được duyệt trong danh mục.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSkill([Bind(Prefix = "SkillInput")] StudentSkillInputModel input)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            Skill? skill = input.SkillId is Guid skillId
                ? await skillService.GetByIdAsync(skillId)
                : null;
            if (skill is null || !skill.IsActive || !skill.IsApproved)
            {
                ModelState.AddModelError("SkillInput.SkillId", "Vui lòng chọn kỹ năng đang hoạt động từ danh sách gợi ý.");
            }

            if (!ModelState.IsValid)
            {
                List<StudentExperience> experiences = await studentProfileService.GetExperiencesAsync(profile.Id);
                return View("Experience", await BuildCareerPageAsync(profile.Id, experiences, skillInput: input));
            }

            try
            {
                await studentProfileService.SetSkillAsync(
                    profile.Id, input.SkillId!.Value, input.ProficiencyLevel, input.YearsOfExperience);
                TempData["SuccessMessage"] = "Đã thêm kỹ năng vào hồ sơ.";
                return RedirectToAction(nameof(Experience));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi thêm kỹ năng {SkillId} vào hồ sơ {StudentProfileId}", input.SkillId, profile.Id);
                ModelState.AddModelError(string.Empty, ex is ArgumentException
                    ? ex.Message
                    : "Không thể thêm kỹ năng lúc này. Vui lòng thử lại.");
                List<StudentExperience> experiences = await studentProfileService.GetExperiencesAsync(profile.Id);
                return View("Experience", await BuildCareerPageAsync(profile.Id, experiences, skillInput: input));
            }
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Sửa mức thành thạo / số năm kinh nghiệm của một kỹ năng đã có trong hồ sơ.
    // Cách chạy: kỹ năng phải có sẵn trong hồ sơ -> lưu mức mới -> quay lại phần kỹ năng của trang.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSkill(Guid skillId, byte proficiencyLevel, decimal? yearsOfExperience)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            // Chỉ sửa kỹ năng đã có; thêm kỹ năng mới phải đi qua AddSkill (chỉ nhận kỹ năng đã duyệt).
            List<StudentSkill> skills = await studentProfileService.GetSkillsAsync(profile.Id);
            StudentSkill? existing = skills.FirstOrDefault(item => item.SkillId == skillId);
            if (existing is null)
            {
                TempData["ErrorMessage"] = "Kỹ năng này không có trong hồ sơ của bạn.";
                return RedirectToAction(nameof(Experience));
            }

            try
            {
                await studentProfileService.SetSkillAsync(profile.Id, skillId, proficiencyLevel, yearsOfExperience);
                TempData["SuccessMessage"] = $"Đã cập nhật kỹ năng {existing.Skill?.Name}.";
            }
            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi cập nhật kỹ năng {SkillId} của hồ sơ {StudentProfileId}", skillId, profile.Id);
                TempData["ErrorMessage"] = "Không thể cập nhật kỹ năng lúc này. Vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Experience), null, null, "skills");
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Gỡ một kỹ năng khỏi hồ sơ.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveSkill(Guid skillId)
    {
        try
        {
            StudentProfile? profile = await GetCurrentProfileAsync();
            if (profile is null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy hồ sơ sinh viên của tài khoản này.";
                return RedirectToAction("ChooseRole", "Account");
            }

            try
            {
                await studentProfileService.RemoveSkillAsync(profile.Id, skillId);
                TempData["SuccessMessage"] = "Đã xóa kỹ năng khỏi hồ sơ.";
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi xóa kỹ năng {SkillId} khỏi hồ sơ {StudentProfileId}", skillId, profile.Id);
                TempData["ErrorMessage"] = "Không thể xóa kỹ năng lúc này. Vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Experience));
        }
        catch (Exception ex)
        {
            return this.UnexpectedError(ex);
        }
    }

    // Lấy hồ sơ của sinh viên đang đăng nhập.
    private async Task<StudentProfile?> GetCurrentProfileAsync()
    {
        try
        {
            // Luôn lấy hồ sơ theo tài khoản đã đăng nhập, không nhận StudentProfileId từ biểu mẫu.
            User? currentUser = await userManager.GetUserAsync(User);
            return currentUser is null
                ? null
                : await studentProfileService.GetByUserIdAsync(currentUser.Id);
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(GetCurrentProfileAsync));
            throw;
        }
    }

    // Gom dữ liệu cho trang hồ sơ. input khác null là form vừa nhập bị lỗi, cần giữ lại giá trị người dùng đã gõ.
    private async Task<StudentProfilePageViewModel> BuildPageModelAsync(
        StudentProfile profile,
        StudentProfileEditInputModel? input = null,
        bool openEditor = false)
    {
        try
        {
            // Chỉ đưa các trường được phép chỉnh sửa vào biểu mẫu, tránh bind trực tiếp entity.
            input ??= new StudentProfileEditInputModel
            {
                FullName = profile.FullName,
                FamilyName = profile.FamilyName,
                GivenName = profile.GivenName,
                DateOfBirth = profile.DateOfBirth,
                Gender = profile.Gender,
                PhoneNumber = profile.PhoneNumber,
                ProvinceCode = profile.ProvinceCode,
                WardCode = profile.WardCode,
                StreetAddress = profile.StreetAddress,
                Headline = profile.Headline,
                Summary = profile.Summary,
                AvatarUrl = profile.AvatarUrl
            };

            List<Province> provinces = await locationService.GetProvincesAsync();
            List<Ward> wards = input.ProvinceCode is int provinceCode
                ? await locationService.GetWardsAsync(provinceCode)
                : [];

            User? currentUser = await userManager.GetUserAsync(User);
            int? savedProvinceCode = profile.ProvinceCode;

            return new StudentProfilePageViewModel
            {
                Input = input,
                Provinces = provinces,
                Wards = wards,
                Profile = profile,
                Email = currentUser?.Email,
                ProvinceName = savedProvinceCode is int code ? provinces.FirstOrDefault(p => p.Code == code)?.Name : null,
                Educations = await studentProfileService.GetEducationsAsync(profile.Id),
                Experiences = await studentProfileService.GetExperiencesAsync(profile.Id),
                Skills = await studentProfileService.GetSkillsAsync(profile.Id),
                CVs = await cvService.GetByStudentAsync(profile.Id),
                OpenEditor = openEditor
            };
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(BuildPageModelAsync));
            throw;
        }
    }

    // Gom dữ liệu cho trang học vấn: danh sách đã lưu, form và danh mục trường, chuyên ngành.
    private async Task<StudentEducationPageViewModel> BuildEducationPageAsync(
        List<StudentEducation> educations,
        StudentEducationEditInputModel input)
    {
        try
        {
            List<University> universities = await universityService.GetActiveAsync();
            List<Major> majors = await majorService.GetActiveAsync();

            // Giữ lựa chọn đang dùng được hiển thị nếu danh mục đã bị ngừng hoạt động.
            foreach (StudentEducation education in educations)
            {
                if (education.University is not null
                    && universities.All(item => item.Id != education.UniversityId))
                {
                    universities.Add(education.University);
                }
                if (education.Major is not null && majors.All(item => item.Id != education.MajorId))
                {
                    majors.Add(education.Major);
                }
            }

            return new StudentEducationPageViewModel
            {
                Input = input,
                Educations = educations,
                Universities = universities,
                Majors = majors
            };
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(BuildEducationPageAsync));
            throw;
        }
    }

    // Kiểm tra trường và chuyên ngành đã chọn tồn tại và còn dùng; lỗi ghi vào ModelState.
    private async Task ValidateEducationReferencesAsync(
        StudentEducationEditInputModel input,
        StudentEducation? educationBeingEdited)
    {
        try
        {
            if (input.UniversityId is Guid universityId)
            {
                University? university = await universityService.GetByIdAsync(universityId);
                // Cho phép giữ tham chiếu cũ đã ngừng hoạt động, nhưng không cho chọn tham chiếu mới đó.
                bool unchangedInactiveUniversity = educationBeingEdited?.UniversityId == universityId;
                if (university is null || (!university.IsActive && !unchangedInactiveUniversity))
                {
                    ModelState.AddModelError("Input.UniversityId", "Trường đã chọn không hợp lệ hoặc không còn hoạt động.");
                }
            }

            if (input.MajorId is Guid majorId && majorId != Guid.Empty)
            {
                Major? major = await majorService.GetByIdAsync(majorId);
                bool unchangedInactiveMajor = educationBeingEdited?.MajorId == majorId;
                if (major is null || (!major.IsActive && !unchangedInactiveMajor))
                {
                    ModelState.AddModelError("Input.MajorId", "Chuyên ngành đã chọn không hợp lệ hoặc không còn hoạt động.");
                }
            }
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(ValidateEducationReferencesAsync));
            throw;
        }
    }

    // Chuyển học vấn trong DB thành dữ liệu cho form sửa.
    private static StudentEducationEditInputModel ToEducationInput(StudentEducation education)
    {
        try
        {
            return new()
            {
                Id = education.Id,
                UniversityId = education.UniversityId,
                MajorId = education.MajorId,
                Degree = education.Degree,
                StartYear = education.StartYear,
                ExpectedGraduationYear = education.ExpectedGraduationYear,
                GPA = education.GPA,
                GPAScale = education.GPAScale,
                Description = education.Description
            };
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(ToEducationInput));
            throw;
        }
    }

    // Gom dữ liệu cho trang kinh nghiệm và kỹ năng; phần nào không truyền vào thì lấy từ DB hoặc để form trống.
    private async Task<StudentCareerPageViewModel> BuildCareerPageAsync(
        Guid studentProfileId,
        List<StudentExperience>? experiences = null,
        StudentExperienceEditInputModel? experienceInput = null,
        StudentSkillInputModel? skillInput = null)
    {
        try
        {
            Skill? selectedSkill = skillInput?.SkillId is Guid skillId
                ? await skillService.GetByIdAsync(skillId)
                : null;
            return new StudentCareerPageViewModel
            {
                ExperienceInput = experienceInput ?? new StudentExperienceEditInputModel(),
                SkillInput = skillInput ?? new StudentSkillInputModel(),
                SelectedSkillName = selectedSkill?.Name,
                Experiences = experiences ?? await studentProfileService.GetExperiencesAsync(studentProfileId),
                Skills = await studentProfileService.GetSkillsAsync(studentProfileId)
            };
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(BuildCareerPageAsync));
            throw;
        }
    }

    // Chuyển kinh nghiệm trong DB thành dữ liệu cho form sửa.
    private static StudentExperienceEditInputModel ToExperienceInput(StudentExperience experience)
    {
        try
        {
            return new()
            {
                Id = experience.Id,
                ExperienceType = experience.ExperienceType,
                Title = experience.Title,
                Organization = experience.Organization,
                StartDate = experience.StartDate,
                EndDate = experience.EndDate,
                Description = experience.Description
            };
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(ToExperienceInput));
            throw;
        }
    }

    // Kiểm tra tỉnh tồn tại và phường thuộc đúng tỉnh; lỗi ghi vào ModelState.
    private async Task ValidateLocationAsync(StudentProfileEditInputModel input)
    {
        try
        {
            if (input.WardCode is not null && input.ProvinceCode is null)
            {
                ModelState.AddModelError("Input.WardCode", "Vui lòng chọn Tỉnh/Thành phố trước.");
                return;
            }

            if (input.ProvinceCode is not int provinceCode)
            {
                return;
            }

            List<Province> provinces = await locationService.GetProvincesAsync();
            if (!provinces.Any(province => province.Code == provinceCode))
            {
                ModelState.AddModelError("Input.ProvinceCode", "Tỉnh/Thành phố đã chọn không hợp lệ.");
                return;
            }

            if (input.WardCode is int wardCode)
            {
                List<Ward> wards = await locationService.GetWardsAsync(provinceCode);
                if (!wards.Any(ward => ward.Code == wardCode))
                {
                    ModelState.AddModelError("Input.WardCode", "Phường/Xã không thuộc Tỉnh/Thành phố đã chọn.");
                }
            }
        }
        catch (Exception ex)
        {
            ex.AddStep(nameof(ValidateLocationAsync));
            throw;
        }
    }
}
