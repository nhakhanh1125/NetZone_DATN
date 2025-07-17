using NETZONE_Shared.DTOs;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System; // Cần thiết cho Action

namespace NetZone_FrontEnd.Services
{
    public interface INotificationService
    {
        // =========================================================
        // PHƯƠNG THỨC HIỆN CÓ CỦA BẠN (Đã thêm vào từ code bạn cung cấp)
        // =========================================================
        Task<HttpResponseMessage> SendNotificationAsync(NotificationCreateDto dto);
        Task<List<UserNotificationDto>> GetMyNotificationsAsync();
        Task<HttpResponseMessage> MarkAsReadAsync(int userNotificationId);

        // =========================================================
        // CÁC THÀNH PHẦN MỚI CẦN THÊM ĐỂ KHẮC PHỤC LỖI VÀ HỖ TRỢ TÍNH NĂNG
        // =========================================================

        // 1. Sự kiện để thông báo số lượng thông báo chưa đọc thay đổi
        // LƯU Ý: Đây là một Event. Nó sẽ được 'Invoke' từ NotificationService
        // và được 'Subscribed' (đăng ký) bởi MainLayout.razor.
        event Action<int> OnUnreadCountChanged;

        // 2. Phương thức để lấy số lượng thông báo chưa đọc cho người dùng hiện tại
        // Sẽ được gọi bởi MainLayout.razor khi khởi tạo hoặc thay đổi vị trí.
        Task<int> GetUnreadNotificationCountForCurrentUser();

        // 3. Phương thức để đánh dấu TẤT CẢ thông báo là đã đọc (cho trang Inbox)
        Task<HttpResponseMessage> MarkAllNotificationsAsReadAsync();

        // 4. Phương thức để xóa một thông báo cụ thể (cho trang Inbox)
        Task<HttpResponseMessage> DeleteNotificationAsync(int userNotificationId);

        // 5. Phương thức để xóa TẤT CẢ thông báo (cho trang Inbox)
        Task<HttpResponseMessage> ClearAllNotificationsAsync();
    }

    public class NotificationService : INotificationService
    {
        private readonly HttpClient _httpClient;

        // Triển khai sự kiện đã khai báo trong interface
        public event Action<int>? OnUnreadCountChanged;

        public NotificationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // =========================================================
        // TRIỂN KHAI CÁC PHƯƠNG THỨC HIỆN CÓ CỦA BẠN
        // =========================================================
        public async Task<HttpResponseMessage> SendNotificationAsync(NotificationCreateDto dto)
        {
            return await _httpClient.PostAsJsonAsync("api/notifications/send", dto);
        }

        public async Task<List<UserNotificationDto>> GetMyNotificationsAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<List<UserNotificationDto>>("api/notifications/my-notifications");
            return response ?? new List<UserNotificationDto>(); // Đảm bảo không trả về null
        }

        public async Task<HttpResponseMessage> MarkAsReadAsync(int userNotificationId)
        {
            return await _httpClient.PostAsync($"api/notifications/mark-as-read/{userNotificationId}", null);
        }

        // =========================================================
        // TRIỂN KHAI CÁC PHƯƠNG THỨC MỚI CẦN THÊM
        // =========================================================

        public async Task<int> GetUnreadNotificationCountForCurrentUser()
        {
            try
            {
                // Đây là endpoint API bạn cần có trên Backend để trả về SỐ LƯỢNG thông báo chưa đọc.
                // Ví dụ: GET /api/notifications/unread-count
                var count = await _httpClient.GetFromJsonAsync<int>("api/notifications/unread-count");
                return count;
            }
            catch (HttpRequestException ex)
            {
                // Xử lý lỗi nếu không lấy được, ví dụ: log lỗi, trả về 0
                Console.WriteLine($"Error fetching unread notification count: {ex.Message}");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An unexpected error occurred while fetching unread notification count: {ex.Message}");
                return 0;
            }
        }

        public async Task<HttpResponseMessage> MarkAllNotificationsAsReadAsync()
        {
            // Đây là endpoint API bạn cần có trên Backend để đánh dấu tất cả thông báo là đã đọc.
            // Ví dụ: POST /api/notifications/mark-all-read
            return await _httpClient.PostAsync("api/notifications/mark-all-read", null);
        }

        public async Task<HttpResponseMessage> DeleteNotificationAsync(int userNotificationId)
        {
            // Đây là endpoint API bạn cần có trên Backend để xóa một thông báo cụ thể.
            // Ví dụ: DELETE /api/notifications/{userNotificationId}
            return await _httpClient.DeleteAsync($"api/notifications/{userNotificationId}");
        }

        public async Task<HttpResponseMessage> ClearAllNotificationsAsync()
        {
            // Đây là endpoint API bạn cần có trên Backend để xóa TẤT CẢ thông báo.
            // Ví dụ: DELETE /api/notifications/clear-all
            return await _httpClient.DeleteAsync("api/notifications/clear-all");
        }

        // Phương thức này sẽ được gọi từ các component khác để kích hoạt sự kiện
        // (ví dụ: sau khi gửi thông báo hoặc đánh dấu đã đọc)
        public void NotifyUnreadCountChanged(int newCount)
        {
            OnUnreadCountChanged?.Invoke(newCount);
        }
    }
}