using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.PayOS
{
    public class CancelBookingRequestDto
    {
        public int OrderCode { get; set; }
        public int BookingId { get; set; }  
    }
}
