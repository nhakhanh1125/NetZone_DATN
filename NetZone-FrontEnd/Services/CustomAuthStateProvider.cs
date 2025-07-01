using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using System.Net.Http; // Đảm bảo có
using System.Net.Http.Headers; // Đảm bảo có
using System.Text.Json;
using System.Threading.Tasks;

namespace NetZone_FrontEnd.Services
{
    // ***** Lớp CustomAuthStateProvider phải nằm trong đây *****
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private readonly ILocalStorageService _localStorage;
        private readonly HttpClient _httpClient; // Inject HttpClient vào đây

        public CustomAuthStateProvider(ILocalStorageService localStorage, HttpClient httpClient)
        {
            _localStorage = localStorage;
            _httpClient = httpClient;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            var token = await _localStorage.GetItemAsync<string>("authToken");
            var identity = new ClaimsIdentity();

            if (!string.IsNullOrWhiteSpace(token))
            {
                // Nếu có token, thiết lập header Authorization cho HttpClient
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                identity = new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt");
            }
            else
            {
                // Nếu không có token, đảm bảo header Authorization không có gì
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }

            var user = new ClaimsPrincipal(identity);
            return new AuthenticationState(user);
        }

        public void NotifyUserAuthentication(string token)
        {
            var authenticatedUser = new ClaimsPrincipal(new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt"));
            var authState = Task.FromResult(new AuthenticationState(authenticatedUser));
            NotifyAuthenticationStateChanged(authState);

            // Cập nhật header Authorization cho HttpClient ngay lập tức
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public void NotifyUserLogout()
        {
            var anonymousUser = new ClaimsPrincipal(new ClaimsIdentity());
            var authState = Task.FromResult(new AuthenticationState(anonymousUser));
            NotifyAuthenticationStateChanged(authState);

            // Xóa header Authorization khi đăng xuất
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }

        // Hàm giúp phân tích các claims từ JWT (đã có trong code AuthController của bạn)
        private IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
        {
            var claims = new List<Claim>();
            var payload = jwt.Split('.')[1];
            var jsonBytes = ParseBase64WithoutPadding(payload);
            var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes);

            if (keyValuePairs != null)
            {
                if (keyValuePairs.TryGetValue("sub", out var sub))
                    claims.Add(new Claim(ClaimTypes.NameIdentifier, sub.ToString()));
                if (keyValuePairs.TryGetValue("email", out var email))
                    claims.Add(new Claim(ClaimTypes.Email, email.ToString()));
                if (keyValuePairs.TryGetValue("role", out var role)) // Tên claim 'role' từ backend
                    claims.Add(new Claim(ClaimTypes.Role, role.ToString()));
                if (keyValuePairs.TryGetValue("FullName", out var fullName)) // Tên claim 'FullName' từ backend
                    claims.Add(new Claim("FullName", fullName.ToString()));
            }

            return claims;
        }

        private byte[] ParseBase64WithoutPadding(string base64)
        {
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
            }
            return Convert.FromBase64String(base64);
        }
    }
}