using NETZONE_Shared.Models;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace NetZone_FrontEnd.Services
{
    public interface IAuthService
    {
        Task<HttpResponseMessage> ChangePassword(ChangePasswordModel model);
    }

    public class AuthService : IAuthService
    {
        private readonly HttpClient _httpClient;

        public AuthService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<HttpResponseMessage> ChangePassword(ChangePasswordModel model)
        {
            // Gọi API đổi mật khẩu từ AuthController
            return await _httpClient.PostAsJsonAsync("api/auth/changepassword", model);
        }
    }
}