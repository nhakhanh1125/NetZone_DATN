using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.Statistics
{
    public class KpiDto
    {
        public decimal CourseRevenue { get; set; }
        public decimal CourtRevenue { get; set; }
        public decimal TotalRevenue { get; set; }
        public int RegisteredUsersCount { get; set; }
    }
}
