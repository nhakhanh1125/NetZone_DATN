using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.DTOs
{
    // DTO để người dùng tạo một yêu cầu hỗ trợ mới
    public class SupportTicketCreateDto
    {
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(200, ErrorMessage = "Tiêu đề không được vượt quá 200 ký tự")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập nội dung yêu cầu")]
        public string Description { get; set; } = string.Empty;
    }

    // DTO để admin phản hồi một yêu cầu
    public class SupportResponseCreateDto
    {
        [Required(ErrorMessage = "Vui lòng nhập nội dung phản hồi")]
        public string Message { get; set; } = string.Empty;
    }

    // DTO để hiển thị một phản hồi
    public class SupportResponseDto
    {
        public int Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime RespondedAt { get; set; }
        public string? ResponderName { get; set; } // Tên của admin đã trả lời
    }

    // DTO để hiển thị một yêu cầu trong danh sách (cho cả user và admin)
    public class SupportTicketListDto
    {
        public int Id { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int ResponseCount { get; set; } // Số lượng phản hồi
    }

    // DTO để hiển thị chi tiết một yêu cầu và các phản hồi của nó
    public class SupportTicketDetailsDto : SupportTicketListDto
    {
        public string Description { get; set; } = string.Empty;
        public string? RequesterName { get; set; } // Tên người gửi yêu cầu
        public List<SupportResponseDto> Responses { get; set; } = new();
    }

    // DTO hợp nhất cho trang thông báo của người dùng
    public class UnifiedNotificationDto
    {
        public string Type { get; set; } // "Thông báo" hoặc "Phản hồi Hỗ trợ"
        public string Title { get; set; } = string.Empty;
        public string PreviewContent { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public bool IsRead { get; set; }
        public string Link { get; set; } = string.Empty; // Đường dẫn khi nhấn vào
    }
}
