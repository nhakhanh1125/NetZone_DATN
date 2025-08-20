using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{

    // NETZONE_Shared.DTOs/CourseRegistrationDto.cs
    public class CourseRegistrationDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Student ID is required.")] 
        public Guid StudentId { get; set; }

        public string? StudentFullName { get; set; } 

        [Required(ErrorMessage = "Course Class ID is required.")] 
        public int CourseClassId { get; set; }

        public string? CourseClassName { get; set; } 
        public string? CourseName { get; set; }     
        public string? CourseClassCoachName { get; set; } 
        public DateTime CourseClassStartDate { get; set; } 
        public DateTime CourseClassEndDate { get; set; }  

        public string? Status { get; set; } 
        public DateTime RegisteredAt { get; set; } 
        public decimal? PaymentAmount { get; set; } 
        public DateTime? PaymentDate { get; set; }  

        
        public bool IsStudentApproved { get; set; } 
    }
}


