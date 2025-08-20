using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.PayOS
{
    public class PaymentDataDto
    {
        [JsonPropertyName("orderCode")]
        public long? OrderCode { get; set; }

        [JsonPropertyName("amount")]
        public long? Amount { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("qrCode")]
        public string? QrCode { get; set; }

        [JsonPropertyName("checkoutUrl")] 
        public string? CheckoutUrl { get; set; }

        [JsonPropertyName("status")] 
        public string? Status { get; set; } 

        [JsonPropertyName("paymentMethods")]
        public List<object>? PaymentMethods { get; set; }

        [JsonPropertyName("createdAt")]
        public DateTime? CreatedAt { get; set; }

        [JsonPropertyName("canceledAt")]
        public DateTime? CanceledAt { get; set; }

        [JsonPropertyName("expiredAt")]
        public DateTime? ExpiredAt { get; set; }

        [JsonPropertyName("signature")]
        public string? Signature { get; set; }
    }

    public class PaymentResponseDto
    {
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("desc")]
        public string? Desc { get; set; }

        [JsonPropertyName("data")]
        public PaymentDataDto? Data { get; set; }
    }
}
