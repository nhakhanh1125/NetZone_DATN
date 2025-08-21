using Microsoft.Extensions.Options;
using NETZONE_Shared.DTOs.PayOS;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http;
using System.Text.Json;
using Net.payOS;
using Net.payOS.Types;
using NETZONE_BackEnd.Configuration;
using NETZONE_BackEnd.Controllers;
namespace NETZONE_BackEnd.Services
{
    public class PayosService
    {
        private readonly PayosConfig _payosConfig;
        private readonly HttpClient _httpClient;

        public PayosService(IOptions<PayosConfig> payosConfig, HttpClient httpClient)
        {
            _payosConfig = payosConfig.Value;
            _httpClient = httpClient;
        }

        private string CreateSignature(string data)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_payosConfig.ChecksumKey));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

        public async Task<string> CreateCoursePaymentLinkAsync(CreatePaymentRequestDto request)
        {
            request.Description = $"Thanh toán đăng ký khóa học: {request.OrderCode}";
            request.ReturnUrl = $"{_payosConfig.ReturnUrl}?orderCode={request.OrderCode}";
            request.CancelUrl = $"{_payosConfig.ReturnUrl}?orderCode={request.OrderCode}&status=cancelled";

            var dataToSign = $"amount={request.Amount}&cancelUrl={request.CancelUrl}&description={request.Description}&orderCode={request.OrderCode}&returnUrl={request.ReturnUrl}";
            request.Signature = CreateSignature(dataToSign);

            var jsonPayload = JsonSerializer.Serialize(request);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/v2/payment-requests", content);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"Lỗi khi gọi PayOS API: {responseString}");

            var paymentResponse = JsonSerializer.Deserialize<PaymentResponseDto>(responseString);
            return paymentResponse?.Data?.CheckoutUrl ?? string.Empty;
        }
        public async Task<PaymentResponseDto> CreatePaymentLink(CreatePaymentRequestDto request)
        {
            request.ReturnUrl = $"{_payosConfig.ReturnUrl}?orderCode={request.OrderCode}";
            request.CancelUrl = $"{_payosConfig.ReturnUrl}?orderCode={request.OrderCode}&status=cancelled";

            var dataToSign = $"amount={request.Amount}&cancelUrl={request.CancelUrl}&description={request.Description}&orderCode={request.OrderCode}&returnUrl={request.ReturnUrl}";
            request.Signature = CreateSignature(dataToSign);

            var jsonPayload = JsonSerializer.Serialize(request);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/v2/payment-requests", content);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Lỗi khi gọi PayOS API: {responseString}");
            }

            return JsonSerializer.Deserialize<PaymentResponseDto>(responseString) ?? new PaymentResponseDto();
        }
    }
}