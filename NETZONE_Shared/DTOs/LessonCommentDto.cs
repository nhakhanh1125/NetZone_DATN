using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.DTOs
{
    public class LessonCommentCreateDto
    {
        [Required]
        public int ClassScheduleId { get; set; }

        [Required]
        public string Content { get; set; }
    }
    public class LessonDetailsDto1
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
}