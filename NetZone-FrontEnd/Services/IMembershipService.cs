// IMembershipService.cs
using NETZONE_Shared.DTOs;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface IMembershipService
{
    Task<List<MembershipPackageListDto>> GetAllAsync(string? searchTerm = null, decimal? minPrice = null, decimal? maxPrice = null, bool? isActiveFilter = null); // THÊM THAM SỐ NÀY
    Task<MembershipPackageDetailsDto?> GetByIdAsync(int id);
    Task<bool> CreateAsync(MembershipPackageCreateDto dto);
    Task<bool> UpdateAsync(MembershipPackageUpdateDto dto);
    Task<bool> DeleteAsync(int id);
}