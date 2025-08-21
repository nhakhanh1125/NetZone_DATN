using NETZONE_Shared.DTOs;

namespace NETZONE_BackEnd.Services
{
    public class CourseService : ICourseService
    {
        private readonly HttpClient _httpClient;
        public CourseService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<HttpResponseMessage> RegisterForClass(CourseRegistrationDto registrationDto)
        {
            // Code này đã có sẵn
            return await _httpClient.PostAsJsonAsync("api/courseregistrations", registrationDto);
        }

        // Thêm phương thức này để gọi API thanh toán
        public async Task<HttpResponseMessage> CreateCoursePaymentLink(int registrationId)
        {
            return await _httpClient.PostAsJsonAsync("api/pay/create-course-payment", new { registrationId = registrationId });
        }
    }

}
