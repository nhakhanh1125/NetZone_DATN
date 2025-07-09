namespace NETZONE_Shared.DTOs
{
    // DTO để hiển thị một học viên trên màn hình điểm danh
    public class AttendanceStudentDto
    {
        public Guid StudentId { get; set; }
        public string? FullName { get; set; }
        public bool IsPresent { get; set; }
    }

    // DTO để gửi dữ liệu điểm danh lên server
    public class MarkAttendanceDto
    {
        public int ScheduleId { get; set; }
        public Guid StudentId { get; set; }
        public bool IsPresent { get; set; }
    }
}