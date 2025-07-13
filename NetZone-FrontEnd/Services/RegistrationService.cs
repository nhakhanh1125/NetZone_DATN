using NETZONE_Shared.DTOs;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace NetZone_FrontEnd.Services
{
    public interface IRegistrationService
    {
        Task<List<CourseRegistrationDto>> GetAllRegistrationsAsync();
        Task<HttpResponseMessage> UpdateRegistrationStatusAsync(int registrationId, string status);
    }

    public class RegistrationService : IRegistrationService
    {
        private readonly HttpClient _httpClient;

        public RegistrationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<CourseRegistrationDto>> GetAllRegistrationsAsync()
        {
            // API này đã có sẵn trong CourseRegistrationsController
            return await _httpClient.GetFromJsonAsync<List<CourseRegistrationDto>>("api/courseregistrations");
        }

        public async Task<HttpResponseMessage> UpdateRegistrationStatusAsync(int registrationId, string status)
        {
            // API này đã có sẵn trong CourseRegistrationsController
            var url = $"api/courseregistrations/{registrationId}/status?status={status}";
            // Gửi yêu cầu PUT với body rỗng
            return await _httpClient.PutAsync(url, null);
        }
    }
}
