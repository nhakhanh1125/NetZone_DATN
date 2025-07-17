using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.CourtBooking
{
    public class CreatePaymentLinkRequestDto
    {
        public int BookingId { get; set; }
    }

    // DTO trả về thông tin link thanh toán cho frontend
    public class CreatePaymentLinkResponseDto
    {
        public string CheckoutUrl { get; set; }
        public long OrderId { get; set; }
    }
}
