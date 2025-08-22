using NETZONE_Shared.DTOs.CourtBooking;

namespace NETZONE_BackEnd.Services
{
    public interface IPaymentService
    {
        Task<CreatePaymentLinkResponseDto?> CreateCourtBookingPaymentAsync(int bookingId);
    }
}
