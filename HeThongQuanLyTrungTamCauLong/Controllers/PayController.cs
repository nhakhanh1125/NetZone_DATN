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

        string clientId = configuration["PayOS:ClientId"]!;
        string apiKey = configuration["PayOS:ApiKey"]!;
        string checksumKey = configuration["PayOS:ChecksumKey"]!;
        _payOS = new PayOS(clientId, apiKey, checksumKey);
    }

    [HttpPost("create-payment-link")]
    [Authorize]
    public async Task<ActionResult<CreatePaymentLinkResponseDto>> CreatePaymentLink([FromBody] CreatePaymentLinkRequestDto requestDto)
    {
        var booking = await _context.CourtBookings.Include(b => b.Court).FirstOrDefaultAsync(b => b.Id == requestDto.BookingId);
        if (booking == null) return NotFound("Booking không tồn tại.");
        if (booking.Status != BookingStatus.Pending) return BadRequest("Booking không ở trạng thái chờ thanh toán.");

        try
        {
            var items = new List<ItemData> { new ItemData(booking.Court.Name, 1, (int)booking.Price) };
            int orderCode = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var finalReturnUrl = requestDto.ReturnUrl ?? _returnUrl;
            var finalCancelUrl = requestDto.CancelUrl ?? _returnUrl;
            int expiredAt = (int)DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();

            var paymentData = new PaymentData(orderCode, (int)booking.Price, $"TT don #{booking.Id}", items, finalReturnUrl, finalCancelUrl) { expiredAt = expiredAt };
            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

            booking.PayosPaymentLink = paymentResult.checkoutUrl;
            booking.PayosOrderCode = orderCode;

            CreateTransactionHistory(booking.UserId, booking.Price, "CourtBookingOnline", $"Tạo yêu cầu thanh toán cho đơn đặt sân #{booking.Id}", "PayOS", "Pending", booking.Id, null);
            await _context.SaveChangesAsync();

            return Ok(new CreatePaymentLinkResponseDto { CheckoutUrl = paymentResult.checkoutUrl, OrderId = paymentResult.orderCode });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo link thanh toán PayOS cho booking ID: {BookingId}", booking.Id);
            return StatusCode(500, "Lỗi hệ thống khi tạo link thanh toán.");
        }
    }

    [HttpPost("create-course-payment")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<CreatePaymentLinkResponseDto>> CreateCoursePayment([FromBody] CoursePaymentRequestDto requestDto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized("User ID is missing.");

        var registration = await _context.CourseRegistrations.Include(cr => cr.CourseClass.Course).FirstOrDefaultAsync(cr => cr.Id == requestDto.RegistrationId && cr.StudentId.ToString() == userId);
        if (registration == null) return NotFound("Không tìm thấy đăng ký khóa học.");
        if (registration.Status != "Pending") return BadRequest("Đăng ký không ở trạng thái chờ thanh toán.");

        var coursePrice = registration.CourseClass.Course.Price;
        int orderCode = int.Parse($"{registration.Id}{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}".Substring(0, 9));

        try
        {
            var items = new List<ItemData> { new ItemData(registration.CourseClass.Course.Name, 1, (int)coursePrice) };
            var description = $"TT hoc phi {registration.CourseClass.Course.Name}";
            description = description.Length > 25 ? description.Substring(0, 25) : description;
            var returnUrlWithType = $"{_returnUrl}?type=course";
            int expiredAt = (int)DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();

            var paymentData = new PaymentData(orderCode, (int)coursePrice, description, items, returnUrlWithType, returnUrlWithType) { expiredAt = expiredAt };
            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

            registration.PayosPaymentLink = paymentResult.checkoutUrl;
            registration.PayosOrderCode = paymentResult.orderCode.ToString();

            CreateTransactionHistory(registration.StudentId, coursePrice, "CourseRegistrationOnline", $"Tạo link thanh toán cho đăng ký khóa học #{registration.Id}", "PayOS", "Pending", null, registration.Id);
            await _context.SaveChangesAsync();

            return Ok(new CreatePaymentLinkResponseDto { CheckoutUrl = paymentResult.checkoutUrl, OrderId = paymentResult.orderCode });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo link thanh toán cho đăng ký khóa học ID: {RegistrationId}", requestDto.RegistrationId);
            return StatusCode(500, "Lỗi hệ thống khi tạo link thanh toán.");
        }
    }

    // Trong file: PayController.cs

    [HttpPost("cancel-booking")]
    [Authorize]
    public async Task<IActionResult> CancelPaymentByUser([FromBody] CancelBookingRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

  
        var booking = await _context.CourtBookings
            .FirstOrDefaultAsync(b => b.PayosOrderCode == request.OrderCode && b.UserId.ToString() == userId);

        if (booking != null)
        {
            if (booking.Status == BookingStatus.Pending)
            {
                // Bước 1: Cập nhật trạng thái đơn hàng
                booking.Status = BookingStatus.Cancelled;
                booking.PayosOrderStatus = "CANCELLED_BY_USER";

                // Bước 2: Tìm và cập nhật TransactionHistory tương ứng
                var transactionToUpdate = await _context.TransactionHistories
                    .FirstOrDefaultAsync(t => t.CourtBookingId == booking.Id && t.Status == "Pending");

                if (transactionToUpdate != null)
                {
                    transactionToUpdate.Status = "Cancelled"; // Hoặc "Cancelled" tùy theo quy ước của bạn
                    transactionToUpdate.Description += " - Giao dịch bị người dùng hủy.";
                    transactionToUpdate.Amount = 0;
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("CourtBooking Id {BookingId} was cancelled by user.", booking.Id);
            }
            return Ok(new { message = "Court booking cancelled successfully." });
        }

  
        var registration = await _context.CourseRegistrations
            .FirstOrDefaultAsync(r => r.PayosOrderCode == request.OrderCode.ToString() && r.StudentId.ToString() == userId);

        if (registration != null)
        {
            if (registration.Status == "Pending")
            {
                // Bước 1: Cập nhật trạng thái đăng ký
                registration.Status = "Cancelled";

                // Bước 2: Tìm và cập nhật TransactionHistory tương ứng
                var transactionToUpdate = await _context.TransactionHistories
                    .FirstOrDefaultAsync(t => t.CourseRegistrationId == registration.Id && t.Status == "Pending");

                if (transactionToUpdate != null)
                {
                    transactionToUpdate.Status = "Cancelled";
                    transactionToUpdate.Description += " - Giao dịch bị người dùng hủy.";
                    transactionToUpdate.Amount = 0;
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("CourseRegistration Id {RegistrationId} was cancelled by user.", registration.Id);
            }
            return Ok(new { message = "Course registration cancelled successfully." });
        }

        _logger.LogWarning("Cancel request for OrderCode {OrderCode} processed but no matching pending order found for user.", request.OrderCode);
        return Ok(new { message = "Request processed." });
    }

    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> HandlePayosWebhook([FromBody] WebhookType webhookBody)
    {
        try
        {
            WebhookData webhookData = _payOS.verifyPaymentWebhookData(webhookBody);
            _logger.LogInformation("Webhook received: OrderCode = {OrderCode}, Code = {Code}", webhookData.orderCode, webhookData.code);

            // Tìm cả booking và registration
            var booking = await _context.CourtBookings.FirstOrDefaultAsync(b => b.PayosOrderCode == webhookData.orderCode);
            var registration = booking == null
                ? await _context.CourseRegistrations.FirstOrDefaultAsync(r => r.PayosOrderCode == webhookData.orderCode.ToString())
                : null;

            if (booking == null && registration == null)
            {
                _logger.LogWarning("Webhook không tìm thấy đơn hàng cho OrderCode: {OrderCode}", webhookData.orderCode);
                return Ok();
            }

            var transactionToUpdate = await _context.TransactionHistories
                .FirstOrDefaultAsync(t => (booking != null && t.CourtBookingId == booking.Id) || (registration != null && t.CourseRegistrationId == registration.Id));

            if (transactionToUpdate == null || transactionToUpdate.Status != "Pending")
            {
                _logger.LogWarning("Không tìm thấy giao dịch đang chờ xử lý cho OrderCode: {OrderCode}", webhookData.orderCode);
                return Ok();
            }

        

            if (webhookData.code == "00") // Giao dịch thành công
            {
                transactionToUpdate.Status = "Success";
                transactionToUpdate.Description += " - Thanh toán thành công qua PayOS.";

                if (booking != null)
                {
                    booking.Status = BookingStatus.Confirmed;
                    _logger.LogInformation("CourtBooking Id {BookingId} status updated to Confirmed.", booking.Id);
                }
                else if (registration != null)
                {
                   
                    registration.Status = "Confirmed";
                    _logger.LogInformation("CourseRegistration Id {RegistrationId} status updated to Confirmed.", registration.Id);
                }
            }
            else // Giao dịch thất bại
            {
                transactionToUpdate.Status = "Cancelled";
                transactionToUpdate.Amount = 0; // Ghi nhận doanh thu là 0
                transactionToUpdate.Description += $" - Giao dịch thất bại/hủy với mã PayOS: {webhookData.code}.";

                if (booking != null)    
                {
                    booking.Status = BookingStatus.Cancelled;
                    _logger.LogInformation("CourtBooking Id {BookingId} status updated to Cancelled due to failed payment.", booking.Id);
                }
                else if (registration != null)
                {
                    // Cập nhật trạng thái cho đăng ký khóa học thất bại
                    registration.Status = "Cancelled";
                    _logger.LogInformation("CourseRegistration Id {RegistrationId} status updated to Cancelled due to failed payment.", registration.Id);
                }
            }

            transactionToUpdate.TransactionDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xử lý webhook từ PayOS.");
            return BadRequest();
        }
    }

    private void CreateTransactionHistory(Guid? userId, decimal amount, string type, string description, string paymentMethod, string status, int? bookingId, int? registrationId)
    {
        var transaction = new TransactionHistory
        {
            UserId = userId,
            TransactionDate = DateTime.UtcNow,
            Amount = amount,
            Type = type,
            Description = description,
            PaymentMethod = paymentMethod,
            Status = status,
            CourtBookingId = bookingId,
            CourseRegistrationId = registrationId
        };
        _context.TransactionHistories.Add(transaction);
    }

    public class CoursePaymentRequestDto { public int RegistrationId { get; set; } }
}
