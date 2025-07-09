using Microsoft.Extensions.Options;
using NETZONE_BackEnd.Configuration;
using NETZONE_Shared.DTOs.PayOS; // DTOs của PayOS API
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace NETZONE_BackEnd.Services
{
    public class PayosService
    {
        private readonly PayosConfig _payosConfig;
        private readonly HttpClient _httpClient;
        private readonly ILogger<PayosService> _logger;

        public PayosService(IOptions<PayosConfig> payosConfig, HttpClient httpClient, ILogger<PayosService> logger)
        {
            _payosConfig = payosConfig.Value;
            _httpClient = httpClient;
            _logger = logger;

            _httpClient.BaseAddress = new Uri(_payosConfig.BaseUrl);
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("x-client-id", _payosConfig.ClientId);
            _httpClient.DefaultRequestHeaders.Add("x-api-key", _payosConfig.ApiKey);
        }

        /// <summary>
        /// Tạo yêu cầu thanh toán PayOS (trả về URL/QR Code)
        /// </summary>
        /// <param name="request">Request DTO chứa thông tin thanh toán cho PayOS API</param>
        /// <returns>PaymentResponseDto chứa QR Code URL và Checkout URL</returns>
        public async Task<PaymentResponseDto> CreatePaymentLink(CreatePaymentRequestDto request)
        {
            // Tạo chữ ký (signature) cho request
            var jsonStringForSignature = JsonSerializer.Serialize(request, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            string signature = CreateSignature(jsonStringForSignature, _payosConfig.ChecksumKey);
            request.Signature = signature; // Gán signature vào request DTO

            // Gửi request đến PayOS API
            var jsonBody = JsonSerializer.Serialize(request, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            _logger.LogInformation($"PayOS Request Body: {jsonBody}");

            try
            {
                var httpResponse = await _httpClient.PostAsync("", new StringContent(jsonBody, Encoding.UTF8, "application/json"));

                if (httpResponse.IsSuccessStatusCode)
                {
                    var responseContent = await httpResponse.Content.ReadAsStringAsync();
                    _logger.LogInformation($"PayOS API Response: {responseContent}");
                    return JsonSerializer.Deserialize<PaymentResponseDto>(responseContent) ?? new PaymentResponseDto { Code = "99", Desc = "Invalid API response." };
                }
                else
                {
                    var errorContent = await httpResponse.Content.ReadAsStringAsync();
                    _logger.LogError($"PayOS API Call Failed: {httpResponse.StatusCode}, Content: {errorContent}");
                    return new PaymentResponseDto { Code = "99", Desc = $"API Call failed: {httpResponse.StatusCode} - {errorContent}" };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during PayOS API call.");
                return new PaymentResponseDto { Code = "99", Desc = $"Exception: {ex.Message}" };
            }
        }

        /// <summary>
        /// Xác thực chữ ký của Webhook từ PayOS
        /// </summary>
        /// <param name="webhookJsonBody">Raw JSON body của webhook request</param>
        /// <param name="signature">Chữ ký nhận được từ header 'x-payos-signature'</param>
        /// <returns>True nếu chữ ký hợp lệ, ngược lại False</returns>
        public bool VerifyWebhookSignature(string webhookJsonBody, string signature)
        {
            string calculatedSignature = CreateSignature(webhookJsonBody, _payosConfig.ChecksumKey);
            _logger.LogInformation($"Webhook Verification: Received Sig={signature}, Calculated Sig={calculatedSignature}");
            return calculatedSignature.Equals(signature, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Helper: Tạo Signature (Checksum) cho PayOS
        /// </summary>
        /// <param name="data">Dữ liệu JSON thô (request body hoặc webhook body)</param>
        /// <param name="checksumKey">Checksum Key của bạn từ PayOS</param>
        /// <returns>Chuỗi signature (checksum)</returns>
        private string CreateSignature(string data, string checksumKey)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(checksumKey);
            byte[] valueBytes = Encoding.UTF8.GetBytes(data);

            using (var hmacsha256 = new HMACSHA256(keyBytes))
            {
                byte[] hashBytes = hmacsha256.ComputeHash(valueBytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }
    }
}