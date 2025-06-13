// MembershipService.cs
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json; // Cần thiết cho GetFromJsonAsync, PostAsJsonAsync, PutAsJsonAsync
using System.Threading.Tasks;
using NETZONE_FrontEnd.DTO; // Đảm bảo namespace này đúng
using System.Linq; // Thêm dòng này để sử dụng .Any() cho List<string>

public class MembershipService : IMembershipService // Đảm bảo IMembershipService đã được định nghĩa
{
    private readonly HttpClient _http; // Đây là HttpClient đã được inject

    // URL cơ sở cho các endpoint của API backend liên quan đến gói thành viên
    private readonly string baseUrl = "api/membershippackages";

    public MembershipService(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// Lấy tất cả các gói thành viên từ API backend, có hỗ trợ tìm kiếm, lọc theo giá và trạng thái.
    /// </summary>
    /// <param name="searchTerm">Từ khóa để tìm kiếm gói thành viên theo tên hoặc mô tả.</param>
    /// <param name="minPrice">Giá tối thiểu để lọc.</param>
    /// <param name="maxPrice">Giá tối đa để lọc.</param>
    /// <param name="isActiveFilter">Trạng thái hoạt động để lọc (true/false).</param>
    /// <returns>Danh sách các đối tượng MembershipPackageListDto.</returns>
    public async Task<List<MembershipPackageListDto>> GetAllAsync(string? searchTerm = null, decimal? minPrice = null, decimal? maxPrice = null, bool? isActiveFilter = null) // <-- ĐÃ SỬA: Thêm các tham số mới
    {
        var parameters = new List<string>();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            parameters.Add($"search={searchTerm}");
        }
        if (minPrice.HasValue)
        {
            parameters.Add($"minPrice={minPrice.Value}");
        }
        if (maxPrice.HasValue)
        {
            parameters.Add($"maxPrice={maxPrice.Value}");
        }
        if (isActiveFilter.HasValue) // <-- ĐÃ SỬA: Thêm tham số lọc trạng thái
        {
            parameters.Add($"isActive={isActiveFilter.Value}");
        }

        // Xây dựng URL cuối cùng
        var url = baseUrl;
        if (parameters.Any())
        {
            url += "?" + string.Join("&", parameters);
        }

        // Gửi yêu cầu GET và deserialize JSON trực tiếp vào List<MembershipPackageListDto>
        // GetFromJsonAsync sẽ tự động ném HttpRequestException nếu status code không thành công (ví dụ: 404, 500)
        // Nếu không tìm thấy hoặc lỗi, nó sẽ trả về null, nên dùng ?? new() để trả về danh sách rỗng
        return await _http.GetFromJsonAsync<List<MembershipPackageListDto>>(url) ?? new List<MembershipPackageListDto>();
    }

    /// <summary>
    /// Lấy thông tin chi tiết của một gói thành viên dựa trên ID.
    /// </summary>
    /// <param name="id">ID của gói thành viên.</param>
    /// <returns>Đối tượng MembershipPackageDetailsDto hoặc null nếu không tìm thấy.</returns>
    public async Task<MembershipPackageDetailsDto?> GetByIdAsync(int id)
    {
        // Ví dụ: api/membershippackages/123
        return await _http.GetFromJsonAsync<MembershipPackageDetailsDto>($"{baseUrl}/{id}");
    }

    /// <summary>
    /// Tạo một gói thành viên mới.
    /// </summary>
    /// <param name="dto">Đối tượng MembershipPackageCreateDto chứa thông tin gói mới.</param>
    /// <returns>True nếu tạo thành công, ngược lại là False.</returns>
    public async Task<bool> CreateAsync(MembershipPackageCreateDto dto)
    {
        // Gửi yêu cầu POST với dữ liệu DTO dưới dạng JSON
        // Đảm bảo "api/membershippackages" khớp với route POST của API backend
        var response = await _http.PostAsJsonAsync(baseUrl, dto);
        return response.IsSuccessStatusCode; // Trả về true nếu status code là 2xx
    }

    /// <summary>
    /// Cập nhật thông tin của một gói thành viên hiện có.
    /// </summary>
    /// <param name="dto">Đối tượng MembershipPackageUpdateDto chứa ID và thông tin cập nhật.</param>
    /// <returns>True nếu cập nhật thành công, ngược lại là False.</returns>
    public async Task<bool> UpdateAsync(MembershipPackageUpdateDto dto)
    {
        // Gửi yêu cầu PUT với dữ liệu DTO dưới dạng JSON
        // Đảm bảo đường dẫn bao gồm Id (ví dụ: PUT /api/membershippackages/123)
        var response = await _http.PutAsJsonAsync($"{baseUrl}/{dto.Id}", dto);
        return response.IsSuccessStatusCode;
    }

    /// <summary>
    /// Xóa một gói thành viên dựa trên ID.
    /// </summary>
    /// <param name="id">ID của gói thành viên cần xóa.</param>
    /// <returns>True nếu xóa thành công, ngược lại là False.</returns>
    public async Task<bool> DeleteAsync(int id)
    {
        // Gửi yêu cầu DELETE đến đường dẫn cụ thể (ví dụ: DELETE /api/membershippackages/123)
        var response = await _http.DeleteAsync($"{baseUrl}/{id}");
        return response.IsSuccessStatusCode;
    }
}

// Giả định IMembershipService được định nghĩa như sau:
// public interface IMembershipService
// {
//      Task<List<MembershipPackageListDto>> GetAllAsync(string? searchTerm = null, decimal? minPrice = null, decimal? maxPrice = null, bool? isActiveFilter = null); // <-- ĐÃ SỬA
//      Task<MembershipPackageDetailsDto?> GetByIdAsync(int id);
//      Task<bool> CreateAsync(MembershipPackageCreateDto dto);
//      Task<bool> UpdateAsync(MembershipPackageUpdateDto dto);
//      Task<bool> DeleteAsync(int id);
// }