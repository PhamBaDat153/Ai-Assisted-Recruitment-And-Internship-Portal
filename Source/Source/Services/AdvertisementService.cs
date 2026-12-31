using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Source.Constants;
using Source.Data;
using Source.Models.Entities;
using Source.Models.Search;
using Source.Models.ViewModels;
using Source.Services.Interfaces;
using Source.Utilities;

namespace Source.Services
{
    /// <summary>
    /// Quảng cáo trên các trang công khai: chọn quảng cáo cho từng vị trí, đếm lượt xem / lượt bấm và phần quản trị.
    /// </summary>
    public class AdvertisementService(
        AppDbContext db,
        IFileStorageService fileStorage,
        ILogger<AdvertisementService> logger) : IAdvertisementService
    {
        private const int PageSize = 20;

        // Service sống trong một request, nên các vị trí của cùng một trang dùng chung một lần chọn.
        private readonly Dictionary<string, Dictionary<byte, List<Advertisement>>> _pagePlans = new();

        private static DateOnly Today => DateOnly.FromDateTime(VietnamTime.FromUtc(DateTime.UtcNow));

        // ===== Trang công khai =====

        public async Task<IReadOnlyList<Advertisement>> GetForSlotAsync(byte slotCode)
        {
            AdPageGroup page = AdPositions.PageOf(slotCode);
            if (!_pagePlans.TryGetValue(page.Key, out Dictionary<byte, List<Advertisement>>? plan))
            {
                Dictionary<byte, AdSlotOverview> slots = await LoadSlotsAsync(page.Positions.Select(position => position.Code).ToList());
                plan = Pick(slots.Values);
                _pagePlans[page.Key] = plan;
            }
            return plan.TryGetValue(slotCode, out List<Advertisement>? ads) ? ads : [];
        }

        // Chọn ngẫu nhiên để các quảng cáo thay phiên nhau. Vị trí có ít lựa chọn được chọn trước,
        // nhờ vậy một quảng cáo chạy ở nhiều vị trí không chiếm mất chỗ duy nhất của vị trí khác.
        private static Dictionary<byte, List<Advertisement>> Pick(IEnumerable<AdSlotOverview> slots)
        {
            HashSet<Guid> used = new();
            Dictionary<byte, List<Advertisement>> plan = new();
            foreach (AdSlotOverview slot in slots.Where(slot => slot.MaxVisible > 0).OrderBy(slot => slot.RunningAds.Count))
            {
                Advertisement[] candidates = slot.RunningAds.Where(ad => !used.Contains(ad.Id)).ToArray();
                Random.Shared.Shuffle(candidates);
                List<Advertisement> picked = candidates.Take(slot.MaxVisible).ToList();
                used.UnionWith(picked.Select(ad => ad.Id));
                plan[slot.Code] = picked;
            }
            return plan;
        }

        // Dùng ExecuteUpdate: cộng thẳng trong SQL nên nhiều người xem cùng lúc không ghi đè nhau, và không tạo nhật ký.
        public Task CountViewsAsync(IReadOnlyCollection<Guid> advertisementIds) =>
            db.Advertisements.Where(HasStatus(AdStatus.Running)).Where(ad => advertisementIds.Contains(ad.Id))
                .ExecuteUpdateAsync(update => update.SetProperty(ad => ad.ViewCount, ad => ad.ViewCount + 1));

        // Lấy địa chỉ đích của quảng cáo đang chạy và cộng một lượt bấm ngay trong SQL (không sợ hai người bấm cùng lúc).
        public async Task<string?> OpenAsync(Guid advertisementId, bool countClick)
        {
            IQueryable<Advertisement> running = db.Advertisements.Where(HasStatus(AdStatus.Running)).Where(ad => ad.Id == advertisementId);
            string? targetUrl = await running.Select(ad => ad.TargetUrl).FirstOrDefaultAsync();
            if (targetUrl != null && countClick)
            {
                await running.ExecuteUpdateAsync(update => update.SetProperty(ad => ad.ClickCount, ad => ad.ClickCount + 1));
            }
            return targetUrl;
        }

        // ===== Trang quản trị =====

        // Cách chạy: lọc theo từ khóa và khu vực -> đếm từng trạng thái -> lọc trạng thái đang chọn -> phân trang.
        // Quảng cáo đã kết thúc xếp cuối.
        public async Task<AdminAdListViewModel> SearchAsync(AdminAdFilters filters)
        {
            DateOnly today = Today;
            IQueryable<Advertisement> matches = db.Advertisements.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filters.Q))
            {
                string keyword = filters.Q.Trim();
                matches = matches.Where(ad => ad.Title.Contains(keyword) || ad.SponsorName.Contains(keyword));
            }
            if (AdPositions.Pages.FirstOrDefault(page => page.Key == filters.Area) is { } area)
            {
                List<byte> codes = area.Positions.Select(position => position.Code).ToList();
                matches = matches.Where(ad => ad.Placements.Any(placement => codes.Contains(placement.SlotCode)));
            }

            Dictionary<AdStatus, int> counts = new();
            foreach (AdStatus status in Enum.GetValues<AdStatus>())
            {
                counts[status] = await matches.CountAsync(HasStatus(status));
            }

            IQueryable<Advertisement> filtered = filters.Status is { } selected ? matches.Where(HasStatus(selected)) : matches;
            PagedResult<Advertisement> results = await PagedResult<Advertisement>.LoadAsync(
                filtered.Include(ad => ad.Placements)
                    .OrderBy(ad => ad.EndDate < today)
                    .ThenByDescending(ad => ad.CreatedAt)
                    .ThenBy(ad => ad.Id),
                filters.Page, PageSize);

            return new AdminAdListViewModel(
                filters,
                results,
                results.Items.Select(ad => new AdminAdRow(ad, StatusOf(ad, today))).ToList(),
                counts,
                await LoadSlotsAsync(AdPositions.All.Select(position => position.Code).ToList()),
                today);
        }

        // Lưu số quảng cáo hiện cùng lúc ở từng vị trí; vượt sức chứa của vị trí thì báo lỗi và không lưu gì.
        public async Task SetSlotLimitsAsync(IReadOnlyDictionary<byte, byte> limits)
        {
            List<AdSlot> slots = await db.AdSlots.ToListAsync();
            foreach (AdSlot slot in slots)
            {
                if (limits.TryGetValue(slot.Code, out byte limit) && AdPositions.Find(slot.Code) is { } position)
                {
                    if (limit > position.Capacity)
                    {
                        throw new ArgumentException($"Vị trí {slot.Code} hiện được tối đa {position.Capacity} quảng cáo.");
                    }
                    slot.MaxVisible = limit;
                }
            }
            await db.SaveChangesAsync();
        }

        // Chuẩn bị form thêm / sửa. input khác null là dữ liệu vừa nhập bị lỗi, được giữ lại. Id không tồn tại trả null.
        public async Task<AdminAdEditViewModel?> CreateFormAsync(Guid? id, AdvertisementInput? input = null)
        {
            Advertisement? ad = null;
            if (id.HasValue)
            {
                ad = await db.Advertisements.AsNoTracking().Include(item => item.Placements).FirstOrDefaultAsync(item => item.Id == id);
                if (ad == null)
                {
                    return null;
                }
            }

            input ??= ad == null
                ? new AdvertisementInput { StartDate = Today, EndDate = Today.AddMonths(1) }
                : new AdvertisementInput
                {
                    Format = ad.Format,
                    Title = ad.Title,
                    SponsorName = ad.SponsorName,
                    Description = ad.Description,
                    ButtonText = ad.ButtonText,
                    ImageAlt = ad.ImageAlt,
                    TargetUrl = ad.TargetUrl,
                    StartDate = ad.StartDate,
                    EndDate = ad.EndDate,
                    IsEnabled = ad.IsEnabled,
                    SlotCodes = ad.Placements.Select(placement => placement.SlotCode).ToList()
                };

            return new AdminAdEditViewModel
            {
                Id = id,
                Input = input,
                ImageUrl = ad?.ImageUrl,
                WideImageUrl = ad?.WideImageUrl,
                SquareImageUrl = ad?.SquareImageUrl,
                SlotNotes = await BuildSlotNotesAsync(id)
            };
        }

        // Lưu quảng cáo. Cách chạy:
        // 1. Lấy bản ghi cũ hoặc tạo mới, kiểm tra đủ ảnh theo dạng quảng cáo.
        // 2. Chép nội dung và cập nhật các vị trí hiển thị.
        // 3. Tải ảnh mới lên, lưu DB, rồi mới xóa ảnh cũ. Lưu lỗi thì xóa ảnh vừa tải.
        public async Task SaveAsync(Guid? id, AdvertisementInput input)
        {
            Advertisement ad;
            if (id.HasValue)
            {
                ad = await db.Advertisements.Include(item => item.Placements).FirstOrDefaultAsync(item => item.Id == id)
                    ?? throw new KeyNotFoundException("Không tìm thấy quảng cáo.");
                ad.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                ad = new Advertisement { Id = Guid.CreateVersion7(), CreatedAt = DateTime.UtcNow };
                db.Advertisements.Add(ad);
            }

            bool isMixed = input.Format == AdFormats.Mixed;
            if (isMixed && ad.ImageUrl == null && input.ImageFile == null)
            {
                throw new ArgumentException("Vui lòng chọn hình ảnh.");
            }
            if (!isMixed && ((ad.WideImageUrl == null && input.WideImageFile == null) || (ad.SquareImageUrl == null && input.SquareImageFile == null)))
            {
                throw new ArgumentException("Dạng Chỉ ảnh cần cả ảnh ngang và ảnh vuông.");
            }

            ad.Format = input.Format;
            ad.Title = input.Title!.Trim();
            ad.SponsorName = input.SponsorName!.Trim();
            ad.TargetUrl = input.TargetUrl!.Trim();
            ad.StartDate = input.StartDate!.Value;
            ad.EndDate = input.EndDate!.Value;
            ad.IsEnabled = input.IsEnabled;
            // Chữ của dạng kia để nguyên, đổi dạng qua lại không mất nội dung đã nhập
            if (isMixed)
            {
                ad.Description = input.Description!.Trim();
                ad.ButtonText = input.ButtonText!.Trim();
            }
            else
            {
                ad.ImageAlt = input.ImageAlt!.Trim();
            }

            List<byte> codes = input.UsableSlotCodes();
            foreach (AdvertisementPlacement removed in ad.Placements.Where(placement => !codes.Contains(placement.SlotCode)).ToList())
            {
                ad.Placements.Remove(removed);
            }
            foreach (byte code in codes.Where(code => ad.Placements.All(placement => placement.SlotCode != code)))
            {
                ad.Placements.Add(new AdvertisementPlacement { AdvertisementId = ad.Id, SlotCode = code });
            }

            List<string?> replaced = new();
            List<string> uploaded = new();
            try
            {
                if (isMixed)
                {
                    ad.ImageUrl = await ReplaceImageAsync(ad.ImageUrl, input.ImageFile, 1200, 675);
                }
                else
                {
                    ad.WideImageUrl = await ReplaceImageAsync(ad.WideImageUrl, input.WideImageFile, 1600, 400);
                    ad.SquareImageUrl = await ReplaceImageAsync(ad.SquareImageUrl, input.SquareImageFile, 1080, 1080);
                }
                await db.SaveChangesAsync();
            }
            catch
            {
                // Chưa lưu được thì xóa ảnh vừa tải lên để không để lại tệp mồ côi
                await DeleteImagesAsync(uploaded);
                throw;
            }
            await DeleteImagesAsync(replaced);

            async Task<string?> ReplaceImageAsync(string? currentUrl, IFormFile? file, int width, int height)
            {
                if (file == null)
                {
                    return currentUrl;
                }
                string url = await fileStorage.UploadAdImageAsync(file, width, height);
                uploaded.Add(url);
                replaced.Add(currentUrl);
                return url;
            }
        }

        // Tạm dừng hoặc cho quảng cáo chạy tiếp.
        public async Task SetEnabledAsync(Guid id, bool isEnabled)
        {
            Advertisement ad = await db.Advertisements.FirstOrDefaultAsync(item => item.Id == id)
                ?? throw new KeyNotFoundException("Không tìm thấy quảng cáo.");
            ad.IsEnabled = isEnabled;
            ad.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        // Xóa quảng cáo cùng các vị trí của nó trong DB, sau đó xóa ảnh trên Cloudinary.
        public async Task DeleteAsync(Guid id)
        {
            Advertisement ad = await db.Advertisements.Include(item => item.Placements).FirstOrDefaultAsync(item => item.Id == id)
                ?? throw new KeyNotFoundException("Không tìm thấy quảng cáo.");
            db.Advertisements.Remove(ad);
            await db.SaveChangesAsync();
            await DeleteImagesAsync([ad.ImageUrl, ad.WideImageUrl, ad.SquareImageUrl]);
        }

        // ===== Hàm phụ =====

        // Điều kiện SQL của từng trạng thái; StatusOf bên dưới là cùng quy tắc cho một quảng cáo đã tải lên.
        private static Expression<Func<Advertisement, bool>> HasStatus(AdStatus status)
        {
            DateOnly today = Today;
            return status switch
            {
                AdStatus.Ended => ad => ad.EndDate < today,
                AdStatus.Paused => ad => ad.EndDate >= today && !ad.IsEnabled,
                AdStatus.Upcoming => ad => ad.EndDate >= today && ad.IsEnabled && ad.StartDate > today,
                _ => ad => ad.EndDate >= today && ad.IsEnabled && ad.StartDate <= today
            };
        }

        // Suy ra trạng thái từ ngày và cờ bật: đã hết hạn -> tạm dừng -> chưa tới ngày -> đang chạy.
        private static AdStatus StatusOf(Advertisement ad, DateOnly today) =>
            ad.EndDate < today ? AdStatus.Ended
            : !ad.IsEnabled ? AdStatus.Paused
            : ad.StartDate > today ? AdStatus.Upcoming
            : AdStatus.Running;

        // Các vị trí kèm quảng cáo đang chạy ở đó, sắp hết hạn đứng trước.
        private async Task<Dictionary<byte, AdSlotOverview>> LoadSlotsAsync(List<byte> codes)
        {
            var limits = await db.AdSlots.AsNoTracking()
                .Where(slot => codes.Contains(slot.Code))
                .ToDictionaryAsync(slot => slot.Code, slot => (int)slot.MaxVisible);
            List<Advertisement> running = await db.Advertisements.AsNoTracking()
                .Where(HasStatus(AdStatus.Running))
                .Where(ad => ad.Placements.Any(placement => codes.Contains(placement.SlotCode)))
                .Include(ad => ad.Placements)
                .OrderBy(ad => ad.EndDate)
                .ThenBy(ad => ad.Id)
                .ToListAsync();

            return codes.ToDictionary(code => code, code => new AdSlotOverview(
                code,
                limits.GetValueOrDefault(code),
                running.Where(ad => ad.Placements.Any(placement => placement.SlotCode == code)).ToList()));
        }

        // Ghi chú cạnh mỗi vị trí trong form: vị trí đang tắt hoặc phải thay phiên với quảng cáo khác.
        private async Task<Dictionary<byte, string>> BuildSlotNotesAsync(Guid? currentId)
        {
            Dictionary<byte, string> notes = new();
            foreach (AdSlotOverview slot in (await LoadSlotsAsync(AdPositions.All.Select(position => position.Code).ToList())).Values)
            {
                List<Advertisement> others = slot.RunningAds.Where(ad => ad.Id != currentId).ToList();
                if (slot.MaxVisible == 0)
                {
                    notes[slot.Code] = "Vị trí này đang tắt";
                }
                else if (others.Count >= slot.MaxVisible)
                {
                    notes[slot.Code] = others.Count == 1
                        ? $"Thay phiên với {others[0].SponsorName} đến {others[0].EndDate:dd/MM/yyyy}"
                        : $"Thay phiên với {others.Count} quảng cáo khác";
                }
            }
            return notes;
        }

        // Lỗi khi xóa ảnh cũ không làm hỏng thao tác chính nên chỉ ghi log.
        private async Task DeleteImagesAsync(IEnumerable<string?> urls)
        {
            foreach (string? url in urls.Where(url => url != null))
            {
                try
                {
                    await fileStorage.DeleteFileAsync(url);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Không xóa được ảnh quảng cáo {ImageUrl}", url);
                }
            }
        }
    }
}
