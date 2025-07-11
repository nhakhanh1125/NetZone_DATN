using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.DTOs
{
    public class NotificationCreateDto
    {
        [Required(ErrorMessage = "Tiêu đề là bắt buộc.")]
        [StringLength(200, ErrorMessage = "Tiêu đề không được vượt quá 200 ký tự.")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Nội dung là bắt buộc.")]
        public string Message { get; set; }

        // Tên vai trò để gửi đến (ví dụ: "Student", "Coach").
        // Nếu là null hoặc "All", sẽ gửi cho tất cả mọi người.
        public string? TargetRole { get; set; }
    }

    public class UserNotificationDto
    {
        public int Id { get; set; } // ID của UserNotification
        public int NotificationId { get; set; } // ID của Notification gốc
        public string Title { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public string SentByAdminName { get; set; }
        public bool IsRead { get; set; }
    }
}
