    using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.Feedback
{
    public class FeedbackRequestDto
    {
        [Required(ErrorMessage = "Tiêu đề không được để trống.")]
        [StringLength(100, ErrorMessage = "Tiêu đề không được vượt quá 100 ký tự.")]
        public string Subject { get; set; }

        [Required(ErrorMessage = "Nội dung phản hồi không được để trống.")]
        [StringLength(1000, ErrorMessage = "Nội dung phản hồi không được vượt quá 1000 ký tự.")]
        public string Message { get; set; }

        [Required(ErrorMessage = "ID người dùng không được để trống.")]
        public Guid UserId { get; set; } // ID của người gửi phản hồi
    }
}
