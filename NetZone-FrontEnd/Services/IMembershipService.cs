// IMembershipService.cs
// Đảm bảo namespace được sử dụng là NETZONE_Shared.DTO (không có 's' ở cuối)
using NETZONE_Shared.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface IMembershipService
{
    // Lấy tất cả các gói thành viên với các tùy chọn tìm kiếm và lọc
    Task<List<MembershipPackageListDto>> GetAllAsync(string? searchTerm = null, decimal? minPrice = null, decimal? maxPrice = null, bool? isActiveFilter = null);

    // Lấy chi tiết gói thành viên theo ID
    Task<MembershipPackageDetailsDto?> GetByIdAsync(int id);

    // Tạo gói thành viên mới
    Task<bool> CreateAsync(MembershipPackageCreateDto dto);

    // Cập nhật gói thành viên hiện có
    Task<bool> UpdateAsync(MembershipPackageUpdateDto dto);

    // Xóa gói thành viên theo ID
    Task<bool> DeleteAsync(int id);
}
