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
        public string Status { get; set; } // "Empty", "Booked", "Locked"
        public string? BookingId { get; set; } // Nếu muốn hiển thị chi tiết khi click
        public string? CustomerName { get; set; } // Tên khách hàng (nếu Status là Booked)
    }
}
