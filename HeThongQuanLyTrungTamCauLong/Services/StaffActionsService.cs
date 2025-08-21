using NETZONE_Shared.DTOs.CourtBooking;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace NETZONE_BackEnd.Services
{
    public class StaffActionsService
    {
        private readonly HttpClient _http;

        public StaffActionsService(HttpClient http)
        {
            _http = http;
        }

        public async Task<HttpResponseMessage> CreateOfflineBooking(StaffBookingRequestDto request)
        {
            return await _http.PostAsJsonAsync("api/StaffActions/offline-booking", request);
        }
    }
}
