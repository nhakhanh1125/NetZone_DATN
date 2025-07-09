using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options; 
using NETZONE_BackEnd.Data;
using NETZONE_BackEnd.Services;
using NETZONE_Shared.DTOs.PayOS; 
using NETZONE_Shared.Models;
using NETZONE_BackEnd.Configuration;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
public class PayController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly PayosService _payosService;
    private readonly PayosConfig _payosConfig; // << THÊM DÒNG NÀY: Khai báo biến để giữ cấu hình >>
    private readonly ILogger<PayController> _logger;

    public PayController(
        ApplicationDbContext context,
        PayosService payosService,
        IOptions<PayosConfig> payosConfigOptions, // << THAY ĐỔI: Nhận IOptions<PayosConfig> >>
        ILogger<PayController> logger)
    {
        _context = context;
        _payosService = payosService;
        _payosConfig = payosConfigOptions.Value; // << THAY ĐỔI: Gán giá trị cấu hình >>
        _logger = logger;
    }

    // DTO cho request tạo thanh toán từ Frontend
    public class PayosCreatePaymentRequestDto
    {
        public int BookingId { get; set; }
        public decimal Amount { get; set; }
    }


    // POST: api/Pay/create-payment - Tạo yêu cầu thanh toán PayOS (gọi từ Frontend)
    [HttpPost("create-payment")]
    [Authorize]
    public async Task<ActionResult<PaymentResponseDto>> CreatePayment([FromBody] PayosCreatePaymentRequestDto requestDto)
    {
        if (requestDto.Amount <= 0 || requestDto.BookingId <= 0)
        {
            return BadRequest("Số tiền hoặc Booking ID không hợp lệ.");
        }

        var booking = await _context.CourtBookings.FindAsync(requestDto.BookingId);
        if (booking == null || booking.Status != BookingStatus.Pending)
        {
            return BadRequest("Booking không tồn tại hoặc không ở trạng thái chờ thanh toán.");
        }

        long orderCode = booking.Id;

        var description = $"Thanh toan dat san #{booking.Id}";
        var bookingName = $"Dat san #{booking.Id} - {booking.BookingDate.ToShortDateString()}";

        // Chuẩn bị CreatePaymentRequestDto cho PayOS Service
        var payosRequest = new CreatePaymentRequestDto
        {
            OrderCode = orderCode,
            Amount = (long)requestDto.Amount,
            Description = description,
            CancelUrl = _payosConfig.ReturnUrl + "?status=cancelled&orderCode=" + orderCode, // << THAY ĐỔI: Sử dụng _payosConfig >>
            ReturnUrl = _payosConfig.ReturnUrl + "?status=success&orderCode=" + orderCode,   // << THAY ĐỔI: Sử dụng _payosConfig >>
            WebhookUrl = _payosConfig.WebhookUrl,                                           // << THAY ĐỔI: Sử dụng _payosConfig >>
            Items = new List<Item> { new Item { Name = bookingName, Quantity = 1, Price = (long)requestDto.Amount } },
            // Thêm thông tin người mua nếu có từ User (lấy từ booking.User hoặc từ Claims)
        };

        var payosResponse = await _payosService.CreatePaymentLink(payosRequest);

        if (payosResponse.Code == "00" && payosResponse.Data != null)
        {
            // Cập nhật PayosPaymentId và PayosPaymentLink vào booking
            booking.PayosPaymentId = payosResponse.Data.OrderCode.ToString();
            booking.PayosPaymentLink = payosResponse.Data.CheckoutUrl; // Bây giờ CheckoutUrl đã có trong DTO
            booking.PayosOrderStatus = payosResponse.Data.Status;     // Bây giờ Status đã có trong DTO

            _context.Entry(booking).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(payosResponse);
        }
        else
        {
            _logger.LogError($"Failed to create PayOS payment link for booking {booking.Id}: {payosResponse.Desc}");
            return StatusCode(500, payosResponse);
        }
    }

    // POST: api/Pay/payos-webhook - Endpoint nhận Webhook/IPN từ PayOS
    [HttpPost("payos-webhook")]
    public async Task<IActionResult> HandlePayosWebhook()
    {
        // PayOS gửi webhook dưới dạng JSON body
        string rawBody;
        using (var reader = new StreamReader(Request.Body, leaveOpen: true))
        {
            rawBody = await reader.ReadToEndAsync();
        }

        // Lấy signature từ header
        if (!Request.Headers.TryGetValue("x-payos-signature", out var signatureHeader))
        {
            _logger.LogWarning("Webhook received without x-payos-signature header.");
            return BadRequest("Missing signature header.");
        }
        string payosSignature = signatureHeader.ToString();

        // Xác thực chữ ký
        if (!_payosService.VerifyWebhookSignature(rawBody, payosSignature))
        {
            _logger.LogWarning($"Invalid PayOS webhook signature. RawBody: {rawBody}");
            return Unauthorized("Invalid webhook signature.");
        }

        // Phân tích dữ liệu webhook
        var webhookData = JsonSerializer.Deserialize<WebhookDataDto>(rawBody);

        if (webhookData?.Data?.OrderCode == null) // Kiểm tra Data.OrderCode trong webhook
        {
            _logger.LogWarning("Webhook data missing OrderCode in Data field.");
            return BadRequest("Missing OrderCode in webhook data.");
        }

        long bookingId = webhookData.Data.OrderCode.Value;

        var booking = await _context.CourtBookings.FindAsync((int)bookingId);
        if (booking == null)
        {
            _logger.LogWarning($"Webhook received for non-existent booking ID: {bookingId}");
            return NotFound("Booking not found.");
        }

        // Cập nhật trạng thái booking dựa trên webhook từ PayOS
        booking.PayosOrderStatus = webhookData.Data.Status; // Lưu trạng thái từ webhook
        booking.PayosWebhookStatus = "COMPLETED"; // Đánh dấu webhook đã được xử lý thành công
        booking.PayosTransactionId = webhookData.Data.PaymentLinkId.ToString(); // Hoặc trường khác nếu có transactionId cụ thể

        if (webhookData.Data.Status == "PAID")
        {
            if (booking.Status != BookingStatus.Confirmed) // Tránh cập nhật nhiều lần
            {
                booking.Status = BookingStatus.Confirmed;
                // Chuyển đổi Unix timestamp (ms) sang DateTime
                booking.PayosPaidAt = DateTimeOffset.FromUnixTimeMilliseconds(webhookData.Data.TransactionDateTime ?? 0).DateTime;
                _logger.LogInformation($"Booking {booking.Id} confirmed via PayOS webhook.");
            }
        }
        else if (webhookData.Data.Status == "CANCELLED" || webhookData.Data.Status == "EXPIRED")
        {
            if (booking.Status != BookingStatus.Cancelled) // Tránh cập nhật nhiều lần
            {
                booking.Status = BookingStatus.Cancelled;
                _logger.LogInformation($"Booking {booking.Id} cancelled/expired via PayOS webhook.");
            }
        }

        _context.Entry(booking).State = EntityState.Modified;
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Webhook processed successfully." });
    }
}