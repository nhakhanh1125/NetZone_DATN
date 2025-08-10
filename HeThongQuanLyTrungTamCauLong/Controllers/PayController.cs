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
            // Sử dụng Unix timestamp làm orderCode
            int orderCode = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var paymentData = new PaymentData(orderCode, (int)booking.Price, $"TT don #{booking.Id}", items, _returnUrl, _returnUrl);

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

            // Log dữ liệu đầu vào
            _logger.LogInformation("Tạo link thanh toán: orderCode={OrderCode}, description={Description}, price={Price}", orderCode, description, coursePrice);

            var paymentData = new PaymentData(
                orderCode,
                (int)coursePrice,
                description,
                items,
                _returnUrl,
                _returnUrl);

            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

            registration.PayosPaymentLink = paymentResult.checkoutUrl;
            registration.PayosOrderCode = paymentResult.orderCode.ToString();

            // Thêm lịch sử giao dịch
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

    public class MembershipPaymentRequestDto { public int PackageId { get; set; } }

    [HttpPost("create-membership-payment")]
    [Authorize]
    public async Task<ActionResult<CreatePaymentResult>> CreateMembershipPayment([FromBody] MembershipPaymentRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _userManager.FindByIdAsync(userId);
        var package = await _context.MembershipPackages.FindAsync(request.PackageId);
        if (package == null) return NotFound("Gói membership không tồn tại.");

        int orderCode = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        try
        {
            var items = new List<ItemData> { new ItemData(package.Name, 1, (int)package.Price) };
            var paymentData = new PaymentData(orderCode, (int)package.Price, $"Mua goi {package.Name}", items, _returnUrl, _returnUrl);
            CreatePaymentResult paymentResult = await _payOS.createPaymentLink(paymentData);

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
                var registration = await _context.CourseRegistrations.FindAsync((int)webhookData.orderCode);
                if (registration != null && registration.Status == "Pending")
                {
                    registration.Status = "Paid";
                    registration.PaymentAmount = webhookData.amount;
                    registration.PaymentDate = DateTime.UtcNow;

                    var transaction = new TransactionHistory
                    {
                        UserId = registration.StudentId,
                        TransactionDate = DateTime.UtcNow,
                        Amount = webhookData.amount,
                        Type = "CourseRegistrationOnline",
                        Description = $"Thanh toán học phí online PayOS cho lớp #{registration.CourseClassId}",
                        PaymentMethod = "PayOS",
                        CourseRegistrationId = registration.Id
                    };
                    _context.TransactionHistories.Add(transaction);
                }
                else
                {
                    var booking = await _context.CourtBookings.FindAsync((int)webhookData.orderCode);
                    if (booking != null && booking.Status == BookingStatus.Pending)
                    {
                        booking.Status = BookingStatus.Confirmed;
                        booking.PayosOrderStatus = "PAID";
                        booking.PayosPaidAt = DateTime.UtcNow;

                        var existingTransaction = await _context.TransactionHistories
                            .FirstOrDefaultAsync(t => t.CourtBookingId == booking.Id);

                        if (existingTransaction != null)
                        {
                            existingTransaction.Type = "CourtBookingOnline";
                            existingTransaction.Description = $"Thanh toán online PayOS cho booking #{booking.Id}";
                            existingTransaction.PaymentMethod = "PayOS";
                            existingTransaction.TransactionDate = DateTime.UtcNow;
                        }
                    }
                }
            }
            else if (webhookData.code == "H0") // Thêm khối này để xử lý đơn hàng bị HỦY hoặc HẾT HẠN
            {
                var registration = await _context.CourseRegistrations.FindAsync((int)webhookData.orderCode);
                if (registration != null && registration.Status == "Pending")
                {
                    registration.Status = "Cancelled";
                    registration.PaymentAmount = webhookData.amount;
                    registration.PaymentDate = DateTime.UtcNow;

                    var transaction = new TransactionHistory
                    {
                        UserId = registration.StudentId,
                        TransactionDate = DateTime.UtcNow,
                        Amount = 0,
                        Type = "CourseRegistrationCancelled",
                        Description = $"Đơn hàng đăng ký khóa học #{registration.CourseClassId} bị hủy",
                        PaymentMethod = "PayOS",
                        CourseRegistrationId = registration.Id
                    };
                    _context.TransactionHistories.Add(transaction);
                }
                else
                {
                    var booking = await _context.CourtBookings.FindAsync((int)webhookData.orderCode);
                    if (booking != null && booking.Status == BookingStatus.Pending)
                    {
                        booking.Status = BookingStatus.Cancelled;
                        booking.PayosOrderStatus = "CANCELLED";
                        booking.PayosPaidAt = DateTime.UtcNow;

                        var existingTransaction = await _context.TransactionHistories
                            .FirstOrDefaultAsync(t => t.CourtBookingId == booking.Id);

                        if (existingTransaction != null)
                        {
                            existingTransaction.Type = "CourtBookingCancelled";
                            existingTransaction.Description = $"Thanh toán online PayOS cho booking #{booking.Id} bị hủy";
                            existingTransaction.PaymentMethod = "PayOS";
                            existingTransaction.TransactionDate = DateTime.UtcNow;
                        }
                    }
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
}

public class CoursePaymentRequestDto
{
    public int RegistrationId { get; set; }
}