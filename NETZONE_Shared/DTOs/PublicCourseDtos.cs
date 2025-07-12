namespace NETZONE_Shared.DTOs
{
    // DTO để hiển thị trong danh sách khóa học công khai
    public class CourseListDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string Level { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
    }

    // DTO để hiển thị thông tin một lớp học ra trang công khai
    public class PublicCourseClassDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public int RegisteredCount { get; set; }
        public string? CoachName { get; set; }
        public bool IsRegisteredByCurrentUser { get; set; }
    }

    // DTO để hiển thị chi tiết một khóa học
    public class CourseDetailsDto : CourseListDto
    {
        public List<PublicCourseClassDto> Classes { get; set; } = new();
        public bool IsRegisteredByCurrentUser { get; set; }
    }
}