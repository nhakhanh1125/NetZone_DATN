using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    public class AdminUserDetailDto
    {
        public Guid Id { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? RoleName { get; set; }
        public string? AvatarUrl { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DateOfBirth { get; set; } 
        public string? Gender { get; set; }

        public List<BookingHistoryDto> BookingHistory { get; set; } = new();
        public List<RegistrationHistoryDto> RegistrationHistory { get; set; } = new();
    }

    public class BookingHistoryDto
    {
        public int BookingId { get; set; }
        public string? CourtName { get; set; }
        public DateTime BookingDate { get; set; }
        public string? TimeSlot { get; set; }
        public decimal Price { get; set; }
        public string? Status { get; set; }
    }

    public class RegistrationHistoryDto
    {
        public int RegistrationId { get; set; }
        public string? CourseName { get; set; }
        public string? ClassName { get; set; }
        public DateTime RegisteredAt { get; set; }
        public string? Status { get; set; }
    }
}
