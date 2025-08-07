using NETZONE_Shared.DTOs;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace NetZone_FrontEnd.Services
{
    /// Định nghĩa các hợp đồng cho dịch vụ thông báo,
    /// bao gồm lấy, gửi, và cập nhật trạng thái thông báo.
    public interface INotificationService
    {
        Task<HttpResponseMessage> SendNotificationAsync(NotificationCreateDto dto);
        Task<List<UserNotificationDto>> GetMyNotificationsAsync();
        Task<int> GetUnreadCountAsync();
        Task<HttpResponseMessage> MarkAsReadAsync(int userNotificationId);
        Task<HttpResponseMessage> MarkAllNotificationsAsReadAsync();
        Task<HttpResponseMessage> DeleteNotificationAsync(int userNotificationId);
        Task<HttpResponseMessage> ClearAllNotificationsAsync();
    }


    /// Triển khai dịch vụ thông báo, chịu trách nhiệm gọi các API endpoint từ backend.
 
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

        public async Task<List<UserNotificationDto>> GetMyNotificationsAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<List<UserNotificationDto>>("api/notifications/my-notifications");
            return response ?? new List<UserNotificationDto>();
        }

        public async Task<int> GetUnreadCountAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<int>("api/notifications/unread-count");
            }
            catch
            {
                return 0;
            }
        }

        public async Task<HttpResponseMessage> MarkAsReadAsync(int userNotificationId)
        {
            return await _httpClient.PostAsync($"api/notifications/mark-as-read/{userNotificationId}", null);
        }

        public async Task<HttpResponseMessage> MarkAllNotificationsAsReadAsync()
        {
            return await _httpClient.PostAsync("api/notifications/mark-all-read", null);
        }

        public async Task<HttpResponseMessage> DeleteNotificationAsync(int userNotificationId)
        {
            return await _httpClient.DeleteAsync($"api/notifications/{userNotificationId}");
        }

        public async Task<HttpResponseMessage> ClearAllNotificationsAsync()
        {
            return await _httpClient.DeleteAsync("api/notifications/clear-all");
        }
    }
}