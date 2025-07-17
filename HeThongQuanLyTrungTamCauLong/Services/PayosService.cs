using Microsoft.Extensions.Options;
using NETZONE_Shared.DTOs.PayOS;
using System.Security.Cryptography;
using System.Text;
using NETZONE_BackEnd.Configuration;
using System.Net.Http;
using System.Text.Json;
namespace NETZONE_BackEnd.Services
{
    public class PayosService
    {
        private readonly PayosConfig _payosConfig;
        private readonly IHttpClientFactory _httpClientFactory;

        public PayosService(IOptions<PayosConfig> payosConfig, IHttpClientFactory httpClientFactory)
        {
            _payosConfig = payosConfig.Value;
            _httpClientFactory = httpClientFactory;
        }

        /// <summary>
        /// Tạo chữ ký HMAC_SHA256 theo yêu cầu của PayOS.
        /// </summary>
        private string CreateSignature(string data)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_payosConfig.ChecksumKey));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

        /// <summary>
        /// Gọi API của PayOS để tạo link thanh toán.
        /// </summary>
        public async Task<PaymentResponseDto> CreatePaymentLink(CreatePaymentRequestDto request)
        {
            // Gán các URL từ config
            request.ReturnUrl = $"{_payosConfig.ReturnUrl}?orderCode={request.OrderCode}";
            request.CancelUrl = $"{_payosConfig.ReturnUrl}?orderCode={request.OrderCode}&status=cancelled";

            // Dữ liệu để tạo chữ ký phải được sắp xếp theo thứ tự alphabet
            var dataToSign = $"amount={request.Amount}&cancelUrl={request.CancelUrl}&description={request.Description}&orderCode={request.OrderCode}&returnUrl={request.ReturnUrl}";

            request.Signature = CreateSignature(dataToSign);

            var httpClient = _httpClientFactory.CreateClient("PayOS");
            var jsonPayload = JsonSerializer.Serialize(request);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync("/v2/payment-requests", content);

            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // Ghi log lỗi ở đây nếu cần
                throw new Exception($"Lỗi khi gọi PayOS API: {responseString}");
            }

            return JsonSerializer.Deserialize<PaymentResponseDto>(responseString) ?? new PaymentResponseDto();
        }
    }
}
