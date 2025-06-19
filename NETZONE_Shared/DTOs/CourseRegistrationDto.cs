using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    public class CourseRegistrationDto
    {
        public int Id { get; set; }
        public Guid StudentId { get; set; }
        public string? StudentFullName { get; set; }
        public int CourseClassId { get; set; }
        public string? CourseName { get; set; }
        public string? Status { get; set; }
        public DateTime RegisteredAt { get; set; }
        public decimal? PaymentAmount { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string? CourseClassName { get; set; }

    }
}
