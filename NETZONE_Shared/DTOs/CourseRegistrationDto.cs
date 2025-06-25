using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    public class CourseRegistrationDto
    {
        public int Id { get; set; }
        public Guid StudentId { get; set; }
        public string? StudentFullName { get; set; } // Tên đầy đủ của học viên
        public int CourseClassId { get; set; }
        public string? CourseClassName { get; set; } // Tên lớp học (CourseClass.Name)
        public string? CourseName { get; set; }     // Tên khóa học (CourseClass.Course.Name)
        public string? Status { get; set; }
        public DateTime RegisteredAt { get; set; }
        public decimal? PaymentAmount { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string? CourseClassCoachName { get; set; } // Tên HLV của lớp học
        public DateTime CourseClassStartDate { get; set; } // Ngày bắt đầu của lớp học
        public DateTime CourseClassEndDate { get; set; }   // Ngày kết thúc của lớp học
    }
}
