using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Net.payOS;
using Net.payOS.Types;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs.CourtBooking;
using NETZONE_Shared.DTOs.PayOS;
using NETZONE_Shared.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace NETZONE_BackEnd.Controllers;

[Route("api/pay")]
[ApiController]
public class PayController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PayController> _logger;
    private readonly PayOS _payOS;
    private readonly string _returnUrl;
    private readonly string _checksumKey;
    private readonly UserManager<ApplicationUser> _userManager;

    public PayController(
       ApplicationDbContext context,
       ILogger<PayController> logger,
       IConfiguration configuration,
       UserManager<ApplicationUser> userManager) 
    {
        _context = context;
        _logger = logger;
        _returnUrl = configuration["PayOS:ReturnUrl"];
        _userManager = userManager; 

        string clientId = configuration["PayOS:ClientId"];
        string apiKey = configuration["PayOS:ApiKey"];
        string checksumKey = configuration["PayOS:ChecksumKey"];
        _payOS = new PayOS(clientId, apiKey, checksumKey);
    }

    [HttpPost("create-payment-link")]
    [Authorize]
    public async Task<ActionResult<CreatePaymentLinkResponseDto>> CreatePaymentLink([FromBody] CreatePaymentLinkRequestDto requestDto)
    {
        var booking = await _context.CourtBookings
            .Include(b => b.Court)
            .FirstOrDefaultAsync(b => b.Id == requestDto.BookingId);

        if (booking == null) return NotFound("Booking không tồn tại.");
        if (booking.Status != BookingStatus.Pending) return BadRequest("Booking không ở trạng thái chờ thanh toán.");

        try
        {
            var items = new List<ItemData> { new ItemData(booking.Court.Name, 1, (int)booking.Price) };
            var paymentData = new PaymentData(booking.Id, (int)booking.Price, $"TT don #{booking.Id}", items, _returnUrl, _returnUrl);

            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

            booking.PayosPaymentLink = paymentResult.checkoutUrl;
            await _context.SaveChangesAsync();

            var response = new CreatePaymentLinkResponseDto
            {
                CheckoutUrl = paymentResult.checkoutUrl,
                OrderId = paymentResult.orderCode
            };
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo link thanh toán PayOS cho booking ID: {BookingId}", booking.Id);
            return StatusCode(500, new { message = "Lỗi hệ thống khi tạo link thanh toán.", error = ex.Message });
        }
    }

    // membership
    public class MembershipPaymentRequestDto { public int PackageId { get; set; } }

    // Thêm phương thức API này vào PayController
    [HttpPost("create-membership-payment")]
    [Authorize]
    public async Task<ActionResult<CreatePaymentResult>> CreateMembershipPayment([FromBody] MembershipPaymentRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _userManager.FindByIdAsync(userId);
        var package = await _context.MembershipPackages.FindAsync(request.PackageId);
        if (package == null) return NotFound("Gói membership không tồn tại.");

        // Tạo một đơn hàng tạm thời, hoặc dùng một logic tạo orderCode duy nhất
        int orderCode = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        try
        {
            var items = new List<ItemData> { new ItemData(package.Name, 1, (int)package.Price) };
            var paymentData = new PaymentData(orderCode, (int)package.Price, $"Mua goi {package.Name}", items, _returnUrl, _returnUrl);
            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

            // Lưu lại thông tin đơn hàng/thanh toán đang chờ
            // Ví dụ: bạn có thể tạo một bản ghi UserMembership với trạng thái "Pending"

            return Ok(paymentResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo link thanh toán cho membership.");
            return StatusCode(500, ex.Message);
        }
    }


    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> HandlePayosWebhook([FromBody] WebhookType webhookBody)
    {
        try
        {
            WebhookData webhookData = _payOS.verifyPaymentWebhookData(webhookBody);

            if (webhookData.code == "00") // Thanh toán thành công
            {
                var booking = await _context.CourtBookings.FindAsync((int)webhookData.orderCode);
                if (booking != null && booking.Status == BookingStatus.Pending)
                {
                    // Cập nhật trạng thái booking
                    booking.Status = BookingStatus.Confirmed;
                    booking.PayosOrderStatus = "PAID";
                    booking.PayosPaidAt = DateTime.UtcNow;

                    // TÌM VÀ CẬP NHẬT TRANSACTIONHISTORY ĐÃ CÓ
                    var existingTransaction = await _context.TransactionHistories
                        .FirstOrDefaultAsync(t => t.CourtBookingId == booking.Id);

                    if (existingTransaction != null)
                    {
                        existingTransaction.Type = "CourtBookingOnline";
                        existingTransaction.Description = $"Thanh toán online PayOS cho booking #{booking.Id}";
                        existingTransaction.PaymentMethod = "PayOS";
                        existingTransaction.TransactionDate = DateTime.UtcNow;
                    }

                    await _context.SaveChangesAsync();
                }
            }
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xử lý webhook từ PayOS.");
            return BadRequest();
        }
    }
}