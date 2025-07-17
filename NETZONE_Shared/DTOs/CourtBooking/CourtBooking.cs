//using NETZONE_Shared.Models;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;

//namespace NETZONE_Shared.DTOs.CourtBooking
//{
//    public class CourtBookingDto
//    {
//        public int Id { get; set; }

//        public int CourtId { get; set; }
//        public string CourtName { get; set; }
//        public string CourtLocation { get; set; }

//        public Guid UserId { get; set; }
//        public string UserName { get; set; }

//        public DateTime BookingDate { get; set; }
//        public TimeSpan StartTime { get; set; }
//        public TimeSpan EndTime { get; set; }

//        public decimal OriginalPrice { get; set; }
//        public decimal Price { get; set; }
//        public DateTime BookingTime { get; set; }

//        public BookingStatus Status { get; set; }

//        // PayOS Integration
//        public string? PayosPaymentId { get; set; }
//        public string? PayosPaymentLink { get; set; }
//        public string? PayosOrderStatus { get; set; }
//        public string? PayosTransactionId { get; set; }
//        public DateTime? PayosPaidAt { get; set; }
//        public string? PayosWebhookStatus { get; set; }

//        // Gói đặt sân định kỳ (nếu có)
//        public int? RecurringPackageId { get; set; }
//        public string? RecurringPackageName { get; set; }
//        public string? RecurringScheduleDescription { get; set; }
//    }
//}
