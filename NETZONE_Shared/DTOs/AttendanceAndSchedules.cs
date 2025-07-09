using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    internal class AttendanceAndSchedules
    {
        public class RecurrencePatternDto
        {
            public int Id { get; set; }
            public int CourseClassId { get; set; }
            public DayOfWeek DayOfWeek { get; set; }
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
        }

        public class AttendanceDto
        {
            public int ScheduleId { get; set; }
            public Guid StudentId { get; set; }
            public string FullName { get; set; }
            public bool IsPresent { get; set; }
        }


        public class CreateRecurrencePatternDto
        {
            // Không có Id vì mới tạo
            public int CourseClassId { get; set; }
            public DayOfWeek DayOfWeek { get; set; }
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
        }

 
    }
}
