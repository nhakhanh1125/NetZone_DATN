using NETZONE_Shared.DTOs.Feedback;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace NetZone_FrontEnd.Services
{
    public interface IFeedbackService
    {
        Task<List<FeedbackAdminViewDto>> GetFeedbacksAsync(string? role = null);
    }

    public class FeedbackService : IFeedbackService
    {
        private readonly HttpClient _http;

        public FeedbackService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<FeedbackAdminViewDto>> GetFeedbacksAsync(string? role = null)
        {
            var url = "api/Feedbacks/admin";
            if (!string.IsNullOrEmpty(role))
            {
                url += $"?role={role}";
            }

            var result = await _http.GetFromJsonAsync<List<FeedbackAdminViewDto>>(url);
            return result ?? new List<FeedbackAdminViewDto>();
        }
    }
}