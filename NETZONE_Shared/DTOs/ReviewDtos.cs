using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.DTOs
{
    public class ReviewDto
    {
        public int Id { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? StudentName { get; set; }
        public string? StudentAvatarUrl { get; set; }
    }

    // DTO để học viên gửi một đánh giá mới
    public class CourseReviewCreateDto
    {
        [Required]
        public int CourseId { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Vui lòng chọn từ 1 đến 5 sao.")]
        public int Rating { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung đánh giá của bạn.")]
        public string Comment { get; set; } = string.Empty;
    }

    // DTO để Admin xem và quản lý các đánh giá
    public class CourseReviewAdminDto
    {
        public int Id { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? StudentName { get; set; }
        public string? CourseName { get; set; }
    }
}

