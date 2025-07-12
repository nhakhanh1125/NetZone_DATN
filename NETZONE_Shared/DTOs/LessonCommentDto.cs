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
}