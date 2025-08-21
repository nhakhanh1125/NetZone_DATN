using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.DTOs
{
    // DTOs/CourseDetailsDto.cs
 

    // DTOs/CourseDto.cs
    public class CourseDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int DurationMonths { get; set; }
        public int CategoryId { get; set; }
        public bool IsActive { get; set; }
        public string Level { get; set; }
        public string? CategoryName { get; set; }
        public string? ImageUrl { get; set; }
    }

    // DTOs/CreateCourseDto.cs
    public class CreateCourseDto
    {
        [Required]
        public string Name { get; set; }
        public string? Description { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }
    

        [Range(1, 60)]
        public int DurationMonths { get; set; }

        [Required]
        public int CategoryId { get; set; }

        public bool IsActive { get; set; } = true;

        [Required]
        public string Level { get; set; }
        public string? ImageUrl { get; set; }

    }

    public class UpdateCourseDto : CreateCourseDto
    {
        [Required]
        public int Id { get; set; }
    }

    // DTOs/CreateUpdateCourseDto.cs

    public class CreateUpdateCourseDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên khóa học không được để trống.")]
        [StringLength(100, ErrorMessage = "Tên khóa học không được dài quá 100 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Mô tả không được dài quá 500 ký tự.")]
        public string? Description { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá phải là một số không âm.")]
        public decimal Price { get; set; }

        [Range(1, 120, ErrorMessage = "Thời gian học phải từ 1 đến 120 tháng.")]
        public int DurationMonths { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn cấp độ.")]
        public string? Level { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn một danh mục.")]
        public int CategoryId { get; set; }

        public bool IsActive { get; set; } = true;
        public string? ImageUrl { get; set; }
    }
    // DTOs/CourseCategoryDto.cs
    public class CourseCategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; // Sửa 'CategoryName' thành 'Name' cho nhất quán
        public string? Description { get; set; }
    }

    // DTOs/CreateCourseCategoryDto.cs
    public class CreateCourseCategoryDto
    {
        [Required]
        public string Name { get; set; }
        public string? Description { get; set; }
    }

    public class CreateUpdateDto
    {
        public int Id { get; set; } // Thêm Id để xử lý lỗi 'does not contain a definition for 'Id''
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    // DTOs/UpdateCourseCategoryDto.cs
    public class UpdateCourseCategoryDto
    {
        [Required]
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }
        public string? Description { get; set; }
    }


    // DTOs/CourseDto.cs
    public class CourseDto1 
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string Level { get; set; }
        public double AverageRating { get; set; }
        public bool IsRegistrationOpen { get; set; }
        public string ImageUrl { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
    }

    // DTOs/CourseQueryParameters.cs
    public class CourseQueryParameters
    {
        public int? CategoryId { get; set; }
        public int? MinRating { get; set; }
        public string? Level { get; set; }          
        public bool? IsRegistrationOpen { get; set; }
        public string? SearchTerm { get; set; }    
    }


}
