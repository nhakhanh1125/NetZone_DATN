using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace NetZone_FrontEnd.Models
{
  class CourseDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMonths { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string Level { get; set; }
    public bool IsActive { get; set; }
}

class CreateUpdateCourseDto
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMonths { get; set; }
    public int CategoryId { get; set; }
    public string Level { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

class CourseCategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; }
}


    class CourseCategoryDto2
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
    }

    class CreateUpdateDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
    }

}
