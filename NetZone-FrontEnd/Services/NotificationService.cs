using NETZONE_Shared.DTOs;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace NetZone_FrontEnd.Services
{
    public interface INotificationService
    {
        Task<HttpResponseMessage> SendNotificationAsync(NotificationCreateDto dto);
        Task<List<UserNotificationDto>> GetMyNotificationsAsync();
        Task<HttpResponseMessage> MarkAsReadAsync(int userNotificationId);
    }

    public class NotificationService : INotificationService
    {
        private readonly HttpClient _httpClient;

        public NotificationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<HttpResponseMessage> SendNotificationAsync(NotificationCreateDto dto)
        {
            return await _httpClient.PostAsJsonAsync("api/notifications/send", dto);
        }

        // --- TRIỂN KHAI CÁC PHƯƠNG THỨC MỚI ---
        public async Task<List<UserNotificationDto>> GetMyNotificationsAsync()
        {
            // Gọi API để lấy danh sách thông báo của người dùng
            return await _httpClient.GetFromJsonAsync<List<UserNotificationDto>>("api/notifications/my-notifications");
        }

        public async Task<HttpResponseMessage> MarkAsReadAsync(int userNotificationId)
        {
            // Gọi API để đánh dấu thông báo là đã đọc
            return await _httpClient.PostAsync($"api/notifications/mark-as-read/{userNotificationId}", null);
        }
    }
}
