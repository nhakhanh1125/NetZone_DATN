using System.Net.Http;
using System.Threading.Tasks;
using System;

namespace NetZone_FrontEnd.Services
{
    public interface IUserManagementService
    {
        Task<HttpResponseMessage> ApproveUserAsync(Guid userId);
        Task<HttpResponseMessage> UnapproveUserAsync(Guid userId);
    }

    public class UserManagementService : IUserManagementService
    {
        private readonly HttpClient _httpClient;

        public UserManagementService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<HttpResponseMessage> ApproveUserAsync(Guid userId)
        {
            // Gọi API để duyệt tài khoản
            return await _httpClient.PutAsync($"api/usermanagement/approve/{userId}", null);
        }

        public async Task<HttpResponseMessage> UnapproveUserAsync(Guid userId)
        {
            // Gọi API để hủy duyệt tài khoản
            return await _httpClient.PutAsync($"api/usermanagement/unapprove/{userId}", null);
        }
    }
}
