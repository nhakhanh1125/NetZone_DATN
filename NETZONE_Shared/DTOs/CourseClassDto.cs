using Microsoft.SqlServer.Management.Smo.Agent;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    public class AddSingleLessonDto
    {
        [Required]
        public int CourseClassId { get; set; }

        [Required]
        public DateTime ScheduleDate { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giờ bắt đầu.")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giờ kết thúc.")]
        public TimeSpan EndTime { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn sân.")]
        public int CourtId { get; set; }
    }
    public class LessonDetailsDto
    {
        public DateTime ScheduleDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string? CourtName { get; set; }
        public string? CourtLocation { get; set; }
        public string? LessonComment { get; set; }

        /// <summary>
        /// Trạng thái điểm danh của sinh viên đang xem.
        /// null: Chưa điểm danh, true: Có mặt, false: Vắng mặt.
        /// </summary>
        public bool? IsPresent { get; set; }
    }

    /// <summary>
    /// DTO chính chứa tất cả thông tin cho trang chi tiết lớp học.
    /// </summary>
    public class CourseClassDetailsDto
    {
        public int CourseClassId { get; set; }
        public string CourseClassName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string? CourseDescription { get; set; }
        public string? CourseImageUrl { get; set; }
        public string? CoachName { get; set; }
        public string? CoachAvatarUrl { get; set; } // Ảnh đại diện của HLV
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public List<LessonDetailsDto1> Lessons { get; set; } = new List<LessonDetailsDto1>();
    }
    public class StudentClassDto
    {
        public int CourseClassId { get; set; }
        public string CourseClassName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;

        // Thêm thuộc tính này để lấy URL hình ảnh của khóa học
        public string? CourseImageUrl { get; set; }

        public string? CoachName { get; set; }

        // Trạng thái của lớp học (vd: "Upcoming", "Ongoing", "Completed")
        public string Status { get; set; } = string.Empty;

        // Cần CourseId để tạo link đánh giá
        public int CourseId { get; set; }
    }
    public class ClassScheduleDto
    {
        public int Id { get; set; }
        public int CourseClassId { get; set; }
        public string? CourseClassName { get; set; }
        public string? CourseName { get; set; }

        public int CourseId { get; set; }
        public DateTime ScheduleDate { get; set; }
        public TimeSpan StartTime { get; set; } // PHẢI CÓ THUỘC TÍNH NÀY
        public TimeSpan EndTime { get; set; }   // PHẢI CÓ THUỘC TÍNH NÀY

        // Các thuộc tính Coach và Location
        public Guid? CoachId { get; set; }
        public string? CoachName { get; set; }
        public string? Location { get; set; }

        // true = có mặt, false = vắng mặt, null = chưa điểm danh
        public bool? CurrentUserIsPresent { get; set; }
        public string? CourtName { get; set; }
        public string? CourtLocation { get; set; }
        public string? LessonComment { get; set; }
    }


    // Phiên bản CourseClassDto đã sửa đổi
    public class CourseClassDto
    {
        public int Id { get; set; }
        public string? Name { get; set; } // Đề xuất làm nullable, hoặc đảm bảo luôn có giá trị
        public Guid CoachId { get; set; }
        public string? CoachName { get; set; }
        public int CourseId { get; set; }
        public string? CourseName { get; set; }
        public int Capacity { get; set; }
        public int RegisteredCount { get; set; }
        public int CourseDurationMonths { get; set; } // Thời hạn của khóa học (tính bằng tháng)
        public DateTime RegistrationStart { get; set; }
        public DateTime RegistrationEnd { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Status { get; set; }
        public string? ScheduleSummary { get; set; }
        public int? SessionsPerWeek{ get; set; }
        public string? TimeSlot { get; set; }

        public List<ClassScheduleDto>? Schedules { get; set; }
    }
    public class CourseClassDto2
    {
        public int Id { get; set; }
        public string? Name { get; set; } // Đề xuất làm nullable, hoặc đảm bảo luôn có giá trị
        public Guid CoachId { get; set; }
        public string? CoachName { get; set; }
        public int CourseId { get; set; }
        public string? CourseName { get; set; }
        public int Capacity { get; set; }
        public int RegisteredCount { get; set; }
        public int CourseDurationMonths { get; set; } // Thời hạn của khóa học (tính bằng tháng)
        public DateTime RegistrationStart { get; set; }
        public DateTime RegistrationEnd { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Status { get; set; }
        public string? ScheduleSummary { get; set; }
    
    

        public List<ClassScheduleDto>? Schedules { get; set; }
    }

    public class CourseClassCreateDto
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Tên lớp học là bắt buộc.")]
        [StringLength(100, ErrorMessage = "Tên lớp học không được vượt quá 100 ký tự.")]
        public string? Name { get; set; } // Đề xuất làm nullable và dùng [Required]

        [Required(ErrorMessage = "ID khóa học là bắt buộc.")]
        [Range(1, int.MaxValue, ErrorMessage = "ID khóa học phải là số dương.")]
        public int CourseId { get; set; }

        [Required(ErrorMessage = "ID Huấn luyện viên là bắt buộc.")]
        public Guid CoachId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Sức chứa phải là số dương.")]
        public int Capacity { get; set; }

        [Required(ErrorMessage = "Ngày bắt đầu đăng ký là bắt buộc.")]
        public DateTime RegistrationStart { get; set; }

        [Required(ErrorMessage = "Ngày kết thúc đăng ký là bắt buộc.")]
        public DateTime RegistrationEnd { get; set; }

        [Required(ErrorMessage = "Ngày bắt đầu lớp là bắt buộc.")]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Ngày kết thúc lớp là bắt buộc.")]
        public DateTime EndDate { get; set; }

        [Required(ErrorMessage = "Trạng thái là bắt buộc.")]
        [StringLength(50, ErrorMessage = "Trạng thái không được vượt quá 50 ký tự.")]
        public string? Status { get; set; } // Đề xuất làm nullable và dùng [Required]
      
        public int? SessionsPerWeek { get; set; }
   
        public string? TimeSlot { get; set; }

    }


}
