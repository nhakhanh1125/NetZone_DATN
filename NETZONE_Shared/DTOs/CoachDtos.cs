namespace NETZONE_Shared.DTOs
{
    public class CoachScheduleDto1
    {
        public int ScheduleId { get; set; }
        public DateTime ScheduleDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public bool CanTakeAttendance { get; set; }
    }
    // DTO để hiển thị một lớp học trong danh sách của HLV
    public class CoachClassDto
    {
        public int ClassId { get; set; }
        public string ClassName { get; set; }
        public string CourseName { get; set; }
        public int StudentCount { get; set; }
        public string Status { get; set; }
 
        public List<DayOfWeek>? ScheduleDays { get; set; }
    }

    public class EnrolledStudentDto
    {
        public Guid StudentId { get; set; }
        public string? StudentName { get; set; }
        public int AttendanceCount { get; set; } // Số buổi đã điểm danh
        public int TotalSessions { get; set; }   // Tổng số buổi học của lớp
    }

    // DTO để hiển thị lịch dạy của HLV
    public class CoachScheduleDto
    {
        public int ScheduleId { get; set; }
        public DateTime ScheduleDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool CanTakeAttendance { get; set; }
    }

    // DTO để hiển thị chi tiết một lớp học, bao gồm lịch dạy và danh sách học viên
    public class CoachClassDetailsDto : CoachClassDto
    {
        public List<CoachScheduleDto> Schedules { get; set; } = new();
        public List<EnrolledStudentDto> Students { get; set; } = new();
    }
}