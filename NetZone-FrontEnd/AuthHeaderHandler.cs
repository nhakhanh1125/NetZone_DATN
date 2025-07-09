using Blazored.LocalStorage;
using System.Net.Http.Headers;

public class AuthHeaderHandler : DelegatingHandler
{
    private readonly ILocalStorageService _localStorage;

    public AuthHeaderHandler(ILocalStorageService localStorage)
    {
        _localStorage = localStorage;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Kiểm tra xem đã có header Authorization chưa (để tránh ghi đè)
        if (request.Headers.Authorization == null)
        {
            // Lấy token từ local storage tại thời điểm gửi request
            var token = await _localStorage.GetItemAsync<string>("authToken", cancellationToken);

            if (!string.IsNullOrWhiteSpace(token))
            {
                // Gán header
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        // Chuyển request đi tiếp
        return await base.SendAsync(request, cancellationToken);
    }
}