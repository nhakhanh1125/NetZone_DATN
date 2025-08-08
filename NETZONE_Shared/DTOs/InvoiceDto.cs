using System;
using System.ComponentModel.DataAnnotations;
using NETZONE_Shared.Models;

namespace NETZONE_Shared.DTOs.Invoices
{
    public class InvoiceDto
    {
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public string? FullName { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string? Type { get; set; } // Ví dụ: "CourtBooking", "CourseRegistration"
        public string? Description { get; set; }
        public string? PaymentMethod { get; set; }
        public string? Status { get; set; } // Status của giao dịch, ví dụ: "Success"
        public int? RelatedBookingId { get; set; }
        public int? RelatedRegistrationId { get; set; }
    }

    public class InvoiceQueryParameters
    {
        public string? Status { get; set; }
        public string? Type { get; set; } // "CourtBooking" hoặc "CourseRegistration"
        public string? Period { get; set; } // "day", "week", "month", "year"
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}