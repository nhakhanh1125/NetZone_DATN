using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.CourtBooking
{
    // File: DTOs/CourtBooking/OfflineBookingRequestDto.cs
    public class OfflineBookingRequestDto
    {
        public int CourtId { get; set; }
        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string CustomerPhoneNumber { get; set; }
        public string? CustomerFullName { get; set; }
        public string PaymentMethod { get; set; } // "Cash" hoặc "Transfer"

        public bool IsPaidNow { get; set; } 
    }
}
