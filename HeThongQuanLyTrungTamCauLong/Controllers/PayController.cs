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
        var booking = await _context.CourtBookings
            .Include(b => b.Court)
            .FirstOrDefaultAsync(b => b.Id == requestDto.BookingId);

        if (booking == null) return NotFound("Booking không tồn tại.");
        if (booking.Status != BookingStatus.Pending) return BadRequest("Booking không ở trạng thái chờ thanh toán.");

        try
        {
            var items = new List<ItemData> { new ItemData(booking.Court.Name, 1, (int)booking.Price) };
            int orderCode = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var returnUrlWithType = $"{_returnUrl}?type=booking";

            // TÍNH TOÁN THỜI GIAN HẾT HẠN (NOW + 5 PHÚT)
            int expiredAt = (int)DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();


            var paymentData = new PaymentData(orderCode, (int)booking.Price, $"TT don #{booking.Id}", items, returnUrlWithType, returnUrlWithType)
            {
                // GÁN THỜI GIAN HẾT HẠN
                expiredAt = expiredAt
            };

            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

            booking.PayosPaymentLink = paymentResult.checkoutUrl;
            booking.PayosOrderCode = orderCode;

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

    [HttpPost("create-course-payment")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<CreatePaymentLinkResponseDto>> CreateCoursePayment([FromBody] CoursePaymentRequestDto requestDto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized("User ID is missing from token.");

        var registration = await _context.CourseRegistrations
            .Include(cr => cr.CourseClass)
                .ThenInclude(cc => cc.Course)
            .FirstOrDefaultAsync(cr => cr.Id == requestDto.RegistrationId && cr.StudentId == new Guid(userId));

        if (registration == null)
            return NotFound("Không tìm thấy đăng ký khóa học hoặc bạn không có quyền.");

        if (registration.Status != "Pending")
            return BadRequest("Đăng ký không ở trạng thái chờ thanh toán.");

        if (!string.IsNullOrEmpty(registration.PayosPaymentLink))
        {
            return Ok(new CreatePaymentLinkResponseDto
            {
                CheckoutUrl = registration.PayosPaymentLink,
                OrderId = int.TryParse(registration.PayosOrderCode, out var code) ? code : registration.Id
            });
        }

        var coursePrice = registration.CourseClass.Course.Price;
        int orderCode = int.Parse($"{registration.Id}{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}".Substring(0, 9));

        try
        {
            var items = new List<ItemData>
            {
                new ItemData(
                    registration.CourseClass.Course.Name,
                    1,
                    (int)coursePrice)
            };

            var rawDescription = $"TT dang ky khoa hoc {registration.CourseClass.Course.Name}";
            var description = rawDescription.Length > 25 ? rawDescription.Substring(0, 25) : rawDescription;

            _logger.LogInformation("Tạo link thanh toán: orderCode={OrderCode}, description={Description}, price={Price}", orderCode, description, coursePrice);

            var returnUrlWithType = $"{_returnUrl}?type=course";

            // TÍNH TOÁN THỜI GIAN HẾT HẠN (NOW + 5 PHÚT)
            int expiredAt = (int)DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();

            var paymentData = new PaymentData(
                orderCode,
                (int)coursePrice,
                description,
                items,
                returnUrlWithType,
                returnUrlWithType)
            {
                // GÁN THỜI GIAN HẾT HẠN
                expiredAt = expiredAt
            };

            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

            registration.PayosPaymentLink = paymentResult.checkoutUrl;
            registration.PayosOrderCode = paymentResult.orderCode.ToString();

            var transaction = new TransactionHistory
            {
                UserId = registration.StudentId,
                TransactionDate = DateTime.UtcNow,
                Amount = coursePrice,
                Type = "CourseRegistrationOnline",
                Description = $"Tạo link thanh toán PayOS cho đăng ký khóa học #{registration.Id}",
                PaymentMethod = "PayOS",
                CourseRegistrationId = registration.Id
            };
            _context.TransactionHistories.Add(transaction);

            await _context.SaveChangesAsync();

            return Ok(new CreatePaymentLinkResponseDto
            {
                CheckoutUrl = paymentResult.checkoutUrl,
                OrderId = paymentResult.orderCode
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tạo link thanh toán cho đăng ký khóa học ID: {RegistrationId}", registration.Id);
            return StatusCode(500, new { message = "Lỗi hệ thống khi tạo link thanh toán.", error = ex.Message });
        }
    }

    [HttpPost("cancel-booking")]
    [Authorize]
    public async Task<IActionResult> CancelPaymentByUser([FromBody] CancelBookingRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        // Bước 1: Thử tìm đơn Đặt Sân (CourtBooking)
        var booking = await _context.CourtBookings
            .FirstOrDefaultAsync(b => b.PayosOrderCode == request.OrderCode && b.UserId.ToString() == userId);

        if (booking != null)
        {
            if (booking.Status == BookingStatus.Pending)
            {
                booking.Status = BookingStatus.Cancelled;
                booking.PayosOrderStatus = "CANCELLED_BY_USER";
                await _context.SaveChangesAsync();
                _logger.LogInformation("CourtBooking Id {BookingId} was cancelled by user via ReturnUrl.", booking.Id);
            }
            return Ok(new { message = "Court booking cancelled successfully." });
        }

        // Bước 2: Nếu không thấy, thử tìm đơn Đăng Ký Khóa Học (CourseRegistration)
        var registration = await _context.CourseRegistrations
            .FirstOrDefaultAsync(r => r.PayosOrderCode == request.OrderCode.ToString() && r.StudentId.ToString() == userId);

        if (registration != null)
        {
            if (registration.Status == "Pending")
            {
                registration.Status = "Cancelled";
                await _context.SaveChangesAsync();
                _logger.LogInformation("CourseRegistration Id {RegistrationId} was cancelled by user via ReturnUrl.", registration.Id);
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

            var booking = await _context.CourtBookings
                .FirstOrDefaultAsync(b => b.PayosOrderCode == webhookData.orderCode);

            if (booking != null)
            {
                if (webhookData.code == "00" && booking.Status == BookingStatus.Pending) // Thanh toán thành công
                {
                    booking.Status = BookingStatus.Confirmed;
                    booking.PayosOrderStatus = "PAID";
                    booking.PayosPaidAt = DateTime.UtcNow;
                    _logger.LogInformation("CourtBooking Id {BookingId} updated to Confirmed.", booking.Id);
                }
                else if (webhookData.code != "00" && booking.Status == BookingStatus.Pending) // Thanh toán Thất bại/Hủy/Hết hạn
                {
                    booking.Status = BookingStatus.Cancelled;
                    booking.PayosOrderStatus = "CANCELLED";
                    _logger.LogInformation("CourtBooking Id {BookingId} updated to Cancelled.", booking.Id);
                }
            }
            else
            {
                var registration = await _context.CourseRegistrations
                    .FirstOrDefaultAsync(r => r.PayosOrderCode == webhookData.orderCode.ToString());

                if (registration != null)
                {
                    if (webhookData.code == "00" && registration.Status == "Pending") // Thành công
                    {
                        registration.Status = "Paid";
                        registration.PaymentAmount = webhookData.amount;
                        registration.PaymentDate = DateTime.UtcNow;
                        _logger.LogInformation("CourseRegistration Id {RegistrationId} updated to Paid.", registration.Id);
                    }
                    else if (webhookData.code != "00" && registration.Status == "Pending") // Thất bại/Hủy/Hết hạn
                    {
                        registration.Status = "Cancelled";
                        _logger.LogInformation("CourseRegistration Id {RegistrationId} updated to Cancelled.", registration.Id);
                    }
                }
                else
                {
                    _logger.LogWarning("Webhook received for unknown OrderCode: {OrderCode}", webhookData.orderCode);
                }
            }

            await _context.SaveChangesAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xử lý webhook từ PayOS.");
            return BadRequest();
        }
    }
    public class CoursePaymentRequestDto
    {
        public int RegistrationId { get; set; }
    }
}