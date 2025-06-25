using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    public class ClassScheduleDto
    {
        public int Id { get; set; }
        public int CourseClassId { get; set; }
        public DateTime ScheduleDate { get; set; }
        public TimeSpan StartTime { get; set; } // Lấy từ RecurrencePattern
        public TimeSpan EndTime { get; set; }   // Lấy từ RecurrencePattern
        public string CoachName { get; set; }
        public string CourseClassName { get; set; }


        public string CourseName { get; set; } = string.Empty;// Để hiển thị tên coach
    }

    public class CourseClassDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public Guid CoachId { get; set; }
        public string? CoachName { get; set; } // Optional
        public int CourseId { get; set; }
        public string? CourseName { get; set; } // Optional
        public int Capacity { get; set; }
        public DateTime RegistrationStart { get; set; }
        public DateTime RegistrationEnd { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = "Scheduled";
        public List<ClassScheduleDto>? Schedules { get; set; }
    }
    public class CourseClassCreateDto
    {
        public string Name { get; set; }
        public int CourseId { get; set; }
        public Guid CoachId { get; set; }
        public int Capacity { get; set; }
        public DateTime RegistrationStart { get; set; }
        public DateTime RegistrationEnd { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; }
    }


}
