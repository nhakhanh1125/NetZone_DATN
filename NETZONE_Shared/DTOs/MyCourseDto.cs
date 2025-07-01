namespace NETZONE_Shared.DTOs
{
    public class MyCourseDto
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public DateTime RegistrationDate { get; set; }
        public string RegistrationStatus { get; set; } = string.Empty;
    }
}