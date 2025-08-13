using Microsoft.SqlServer.Management.Smo.Agent;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    public class MyScheduleItemDto
    {

        public string EventType { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Location { get; set; } = string.Empty;

        public string? CourseClassName { get; set; }
        public string? CourseName { get; set; }
        public string? CoachName { get; set; }
  
        public bool? IsPresent { get; set; }

        public string? BookingStatus { get; set; }
        public decimal? Price { get; set; }
    }
}
