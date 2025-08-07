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
        // --- Các trường chung ---
        /// <summary>
        /// Loại sự kiện: "CourseLesson" hoặc "CourtBooking".
        /// </summary>
        public string EventType { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Location { get; set; } = string.Empty;

        // --- Các trường dành riêng cho Lịch học (CourseLesson) ---
        public string? CourseClassName { get; set; }
        public string? CourseName { get; set; }
        public string? CoachName { get; set; }
        /// <summary>
        /// Trạng thái điểm danh. null: Chưa điểm danh, true: Có mặt, false: Vắng mặt.
        /// </summary>
        public bool? IsPresent { get; set; }

        // --- Các trường dành riêng cho Lịch đặt sân (CourtBooking) ---
        /// <summary>
        /// Trạng thái của lịch đặt sân (vd: Confirmed, PendingPayment, Cancelled).
        /// </summary>
        public string? BookingStatus { get; set; }
        public decimal? Price { get; set; }
    }
}
