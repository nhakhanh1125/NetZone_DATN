using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.CourtBooking
{
    public class LockCourtRequestDto
    {
        public int CourtId { get; set; }
        public DateTime Date { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Reason { get; set; } // Lý do khóa sân, ví dụ: "Bảo trì"
    }
}
