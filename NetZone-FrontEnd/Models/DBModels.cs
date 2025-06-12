using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NetZone_FrontEnd.Models
{
   
    public class Court
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }   // Tên hoặc số sân
        public string Location { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; } = true; // khi tạo sân mới, mặc định sân đó sẽ ở trạng thái "đang hoạt động"

        
    }

    // Bảng CourtBooking: đặt sân đơn lẻ
    public class CourtBooking
    {
        [Key]
        public int Id { get; set; }
        public int CourtId { get; set; }
        public Court Court { get; set; }
        public Guid UserId { get; set; }
        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public decimal Price { get; set; }
        // Tham chiếu gói đặt sân định kỳ (nếu có)
        public int? RecurringPackageId { get; set; }
        public RecurringBookingPackage? RecurringPackage { get; set; }
    }

    // Bảng RecurringBookingPackage: gói đặt sân định kỳ (theo tuần/tháng)
    public class RecurringBookingPackage
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public string Name { get; set; }
        // Mô tả lịch định kỳ (ví dụ: Thứ 3 và Thứ 5 hàng tuần)
        public string ScheduleDescription { get; set; }
        public decimal Price { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public ICollection<CourtBooking>? Bookings { get; set; }
    }


 
}
