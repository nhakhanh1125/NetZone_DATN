using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs.PayOS
{
    public class Item
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("price")]
        public long Price { get; set; }
    }

    public class CreatePaymentRequestDto // Request gửi từ Backend tới PayOS API
    {
        [JsonPropertyName("orderCode")]
        public long OrderCode { get; set; }
        public int BookingId { get; set; }


        [JsonPropertyName("amount")]
        public long Amount { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("cancelUrl")]
        public string CancelUrl { get; set; } = string.Empty;

        [JsonPropertyName("returnUrl")]
        public string ReturnUrl { get; set; } = string.Empty;

        [JsonPropertyName("signature")]
        public string Signature { get; set; } = string.Empty;

        [JsonPropertyName("webhookUrl")]
        public string WebhookUrl { get; set; } = string.Empty;

        [JsonPropertyName("items")]
        public List<Item> Items { get; set; } = new List<Item>();

        // Các trường Buyer Info có thể thêm nếu muốn
        [JsonPropertyName("buyerName")] public string? BuyerName { get; set; }
        [JsonPropertyName("buyerEmail")] public string? BuyerEmail { get; set; }
        [JsonPropertyName("buyerPhone")] public string? BuyerPhone { get; set; }
        [JsonPropertyName("buyerAddress")] public string? BuyerAddress { get; set; }
    }
}
