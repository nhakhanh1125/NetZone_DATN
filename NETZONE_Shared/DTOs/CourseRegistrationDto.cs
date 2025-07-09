using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{

    // NETZONE_Shared.DTOs/CourseRegistrationDto.cs
    public class CourseRegistrationDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Student ID is required.")] // <-- THÊM REQUIRED
        public Guid StudentId { get; set; }

        public string? StudentFullName { get; set; } // Sẽ được điền bởi backend khi GET

        [Required(ErrorMessage = "Course Class ID is required.")] // <-- THÊM REQUIRED
        public int CourseClassId { get; set; }

        public string? CourseClassName { get; set; } // Sẽ được điền bởi backend khi GET
        public string? CourseName { get; set; }      // Sẽ được điền bởi backend khi GET
        public string? CourseClassCoachName { get; set; } // Sẽ được điền bởi backend khi GET
        public DateTime CourseClassStartDate { get; set; } // Sẽ được điền bởi backend khi GET
        public DateTime CourseClassEndDate { get; set; }   // Sẽ được điền bởi backend khi GET

        public string? Status { get; set; } // "Pending", "Approved", "Cancelled", v.v.
        public DateTime RegisteredAt { get; set; } // Ngày đăng ký

        public decimal? PaymentAmount { get; set; } // Có thể được gửi từ frontend hoặc đặt ở backend
        public DateTime? PaymentDate { get; set; }  // Có thể được gửi từ frontend hoặc đặt ở backend

        // Thêm trường này nếu bạn muốn hiển thị trạng thái duyệt của học viên
        public bool IsStudentApproved { get; set; } // Dùng để hiển thị trạng thái duyệt tài khoản của học viên
    }
}


