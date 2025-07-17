using NETZONE_Shared.DTOs;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace NetZone_FrontEnd.Services
{
    public interface ICourseService
    {
        Task<List<CourseListDto>> GetPublicCourses();
        Task<CourseDetailsDto> GetCourseDetails(int courseId);
        Task<HttpResponseMessage> RegisterForClass(CourseRegistrationDto registrationDto);
    }

    public class CourseService : ICourseService
    {
        private readonly HttpClient _httpClient;
        private readonly AuthenticationStateProvider _authenticationStateProvider;

        public CourseService(HttpClient httpClient, AuthenticationStateProvider authenticationStateProvider)
        {
            _httpClient = httpClient;
            _authenticationStateProvider = authenticationStateProvider;
        }

        public async Task<List<CourseListDto>> GetPublicCourses()
        {
            // Gọi API để lấy danh sách các khóa học công khai
            return await _httpClient.GetFromJsonAsync<List<CourseListDto>>("api/courses/public");
        }

        public async Task<CourseDetailsDto> GetCourseDetails(int courseId)
        {
            // Gọi API để lấy chi tiết một khóa học
            return await _httpClient.GetFromJsonAsync<CourseDetailsDto>($"api/courses/public/{courseId}");
        }

        public async Task<HttpResponseMessage> RegisterForClass(CourseRegistrationDto registrationDto)
        {
            // Lấy thông tin người dùng hiện tại để đảm bảo họ đã đăng nhập
            var authState = await _authenticationStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;

            if (!user.Identity.IsAuthenticated)
            {
                // Trường hợp này hiếm khi xảy ra nếu UI đã kiểm tra, nhưng vẫn cần để phòng vệ
                return new HttpResponseMessage(System.Net.HttpStatusCode.Unauthorized);
            }

            // Lấy StudentId từ claims của token
            var studentIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
            if (studentIdClaim == null || !Guid.TryParse(studentIdClaim.Value, out var studentId))
            {
                return new HttpResponseMessage(System.Net.HttpStatusCode.BadRequest)
                {
                    ReasonPhrase = "User ID is invalid."
                };
            }

            registrationDto.StudentId = studentId;

            // Gọi API để đăng ký lớp học
            return await _httpClient.PostAsJsonAsync("api/courseregistrations", registrationDto);
        }
    }
}
