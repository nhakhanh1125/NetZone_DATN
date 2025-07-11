using NETZONE_Shared.DTOs;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace NetZone_FrontEnd.Services
{
    public interface IScheduleService
    {
        Task<List<ClassScheduleDto>> GetMySchedulesAsync();
        Task<HttpResponseMessage> GenerateSchedulesAsync(int classId);
        Task<List<ClassScheduleDto>> GetSchedulesForClassAsync(int classId);
    }

    public class ScheduleService : IScheduleService
    {
        private readonly HttpClient _httpClient;

        public ScheduleService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<ClassScheduleDto>> GetMySchedulesAsync()
        {
            return await _httpClient.GetFromJsonAsync<List<ClassScheduleDto>>("api/schedules/my-schedules");
        }

        public async Task<HttpResponseMessage> GenerateSchedulesAsync(int classId)
        {
            // Gửi một yêu cầu POST rỗng đến API
            return await _httpClient.PostAsync($"api/schedules/generate/{classId}", null);
        }

        public async Task<List<ClassScheduleDto>> GetSchedulesForClassAsync(int classId)
        {
            return await _httpClient.GetFromJsonAsync<List<ClassScheduleDto>>($"api/schedules/by-class/{classId}");
        }
    }
}