using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.CourtBooking
{
    public class StaffBookingRequestDto
    {
        [Required]
        public int CourtId { get; set; }
        [Required]
        public DateTime BookingDate { get; set; }
        [Required]
        public TimeSpan StartTime { get; set; }
        [Required]
        public TimeSpan EndTime { get; set; }

        public string? CustomerFullName { get; set; }

        [Required]
        public string? CustomerPhoneNumber { get; set; }

        public string PaymentType { get; set; } = "payos"; // "cash" hoặc "payos"
        public decimal? AmountPaid { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
