using Source.Models.Entities;
using Source.Repositories.Interfaces;
using Source.Services.Interfaces;

namespace Source.Services
{
    /// <summary>
    /// Cài đặt ILocationService.
    /// </summary>
    public class LocationService : ILocationService
    {
        private readonly IProvinceRepository _provinceRepository;
        private readonly IWardRepository _wardRepository;

        public LocationService(IProvinceRepository provinceRepository, IWardRepository wardRepository)
        {
            _provinceRepository = provinceRepository;
            _wardRepository = wardRepository;
        }

        // Lấy danh sách tỉnh / thành phố.
        public async Task<List<Province>> GetProvincesAsync()
        {
            List<Province> provinces = await _provinceRepository.GetActiveAsync();
            return provinces;
        }

        // Lấy danh sách phường / xã của một tỉnh.
        public async Task<List<Ward>> GetWardsAsync(int provinceCode)
        {
            List<Ward> wards = await _wardRepository.GetActiveByProvinceAsync(provinceCode);
            return wards;
        }

        // Kiểm tra phường / xã có thuộc tỉnh không.
        public async Task<bool> IsWardInProvinceAsync(int wardCode, int provinceCode)
        {
            // Bước 1: tìm phường / xã theo mã.
            Ward? ward = await _wardRepository.GetByIdAsync(wardCode);
            if (ward == null)
            {
                return false;
            }

            // Bước 2: so sánh tỉnh chứa phường với tỉnh đã chọn.
            bool isInProvince = ward.ProvinceCode == provinceCode;
            return isInProvince;
        }
    }
}
