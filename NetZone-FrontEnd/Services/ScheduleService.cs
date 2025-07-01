using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization; // Cần cho AuthenticationStateProvider
using NETZONE_Shared.DTOs; // Cần ClassScheduleDto

namespace NetZone_FrontEnd.Services
{
    public class ScheduleService
    {
        private readonly HttpClient _httpClient;
        private readonly AuthenticationStateProvider _authStateProvider;

        public ScheduleService(HttpClient httpClient, AuthenticationStateProvider authStateProvider)
        {
            _httpClient = httpClient;
            _authStateProvider = authStateProvider;
        }

        public async Task<List<ClassScheduleDto>> GetMySchedule()
        {
            var authState = await _authStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;

            if (!user.Identity.IsAuthenticated)
            {
                // Người dùng chưa đăng nhập, không thể lấy lịch học
                return null;
            }

            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                // ID người dùng không hợp lệ
                return null;
            }

            try
            {
                // Gọi API backend để lấy lịch học của người dùng
                // Endpoint này sẽ lấy TẤT CẢ các ClassSchedule liên quan đến các CourseRegistration của người dùng đó
                // mà có Status là "Approved".
                // Bạn cần tạo endpoint này ở backend nếu chưa có.
                var response = await _httpClient.GetAsync($"api/ClassSchedules/my-schedules?studentId={userId}");
                response.EnsureSuccessStatusCode(); // Ném HttpRequestException nếu status code không phải 2xx

                return await response.Content.ReadFromJsonAsync<List<ClassScheduleDto>>();
            }
            catch (HttpRequestException ex)
            {
                Console.Error.WriteLine($"Error in ScheduleService.GetMySchedule: {ex.Message}");
                // Log lỗi chi tiết hơn nếu cần
                throw; // Ném lại ngoại lệ để component có thể bắt và hiển thị
            }
        }
    }
}