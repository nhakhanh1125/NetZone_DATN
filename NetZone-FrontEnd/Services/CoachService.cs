using NETZONE_Shared.DTOs;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace NetZone_FrontEnd.Services
{
    public interface ICoachService
    {
        Task<List<CoachClassDto>> GetMyClassesAsync();
        Task<CoachClassDetailsDto> GetClassDetailsAsync(int classId);
        Task<List<AttendanceStudentDto>> GetAttendanceSheetAsync(int scheduleId);
        Task<HttpResponseMessage> MarkAttendanceAsync(List<MarkAttendanceDto> attendanceData);
    }

    public class CoachService : ICoachService
    {
        private readonly HttpClient _httpClient;

        public CoachService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<CoachClassDto>> GetMyClassesAsync()
        {
            // API này đã có trong CoachController
            return await _httpClient.GetFromJsonAsync<List<CoachClassDto>>("api/coach/my-classes");
        }

        public async Task<CoachClassDetailsDto> GetClassDetailsAsync(int classId)
        {
            // API này đã có trong CoachController
            return await _httpClient.GetFromJsonAsync<CoachClassDetailsDto>($"api/coach/my-classes/{classId}");
        }

        public async Task<List<AttendanceStudentDto>> GetAttendanceSheetAsync(int scheduleId)
        {
            // API này đã có trong ScheduleController
            return await _httpClient.GetFromJsonAsync<List<AttendanceStudentDto>>($"api/schedules/for-attendance/{scheduleId}");
        }

        public async Task<HttpResponseMessage> MarkAttendanceAsync(List<MarkAttendanceDto> attendanceData)
        {
            // API này đã có trong AttendanceController
            return await _httpClient.PostAsJsonAsync("api/attendance/mark", attendanceData);
        }
    }
}
