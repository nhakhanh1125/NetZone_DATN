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
        public string? ImageUrl { get; set; }
    }

    // DTO để hiển thị thông tin một lớp học ra trang công khai
    public class PublicCourseClassDto
    {
        public string? CoachAvatarUrl { get; set; }
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Capacity { get; set; }

        public int RegisteredCount { get; set; }

        public string? CoachName { get; set; }


        // Ngày bắt đầu lớp học
        public DateTime StartDate { get; set; }

        // Thời gian đăng ký (nếu cần hiển thị hoặc lọc)
        public DateTime RegistrationStart { get; set; }
        public DateTime RegistrationEnd { get; set; }
        public int? SessionsPerWeek { get; set; }
        public string TimeSlot { get; set; } = null!;

        // Thuộc tính phụ để biết có còn đăng ký được không
        public bool IsRegistrationOpen =>
            DateTime.UtcNow >= RegistrationStart && DateTime.UtcNow <= RegistrationEnd;
        public bool IsRegisteredByCurrentUser { get; set; }
    }

    // DTO để hiển thị chi tiết một khóa học
    public class CourseDetailsDto
    {
        public int Id { get; set; }
        public string? CoachAvatarUrl { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string Level { get; set; }
        public string CategoryName { get; set; }
        public string ImageUrl { get; set; }
        public DateTime RegistrationStart { get; set; }
        public DateTime RegistrationEnd { get; set; }
        public int SessionsPerWeek { get; set; }
        public string TimeSlot { get; set; } = null!;

        // Thêm trường này
        public double AverageRating { get; set; }

        public List<PublicCourseClassDto> Classes { get; set; }
        public bool IsRegisteredByCurrentUser { get; set; }
    }
}