using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.UI_UX_Court
{
    public class TimeSlotStatus
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public string? Status { get; set; }
        public string? BookingId { get; set; }
        public string? CustomerName { get; set; }
        public int CourtId { get; set; } // Thêm dòng này

    }
}
