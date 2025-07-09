using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.PayOS
{
    public class WebhookDataDto
    {
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("desc")]
        public string? Desc { get; set; }

        [JsonPropertyName("data")]
        public TransactionDataDto? Data { get; set; }

        [JsonPropertyName("signature")]
        public string? Signature { get; set; } // Chữ ký của webhook
    }

    public class TransactionDataDto
    {
        [JsonPropertyName("orderCode")]
        public long? OrderCode { get; set; } // Mã đơn hàng của bạn

        [JsonPropertyName("amount")]
        public long? Amount { get; set; }

        [JsonPropertyName("amountPaid")]
        public long? AmountPaid { get; set; }

        [JsonPropertyName("amountRefunded")]
        public long? AmountRefunded { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; } // Trạng thái giao dịch: PENDING, PAID, CANCELLED, EXPIRED

        [JsonPropertyName("transactionDateTime")] // Thời gian giao dịch (Unix timestamp in milliseconds)
        public long? TransactionDateTime { get; set; }

        [JsonPropertyName("paymentLinkId")]
        public long? PaymentLinkId { get; set; }

        [JsonPropertyName("reference")]
        public string? Reference { get; set; }
    }
}
