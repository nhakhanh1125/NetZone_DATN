using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NETZONE_BackEnd.Controllers;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs.CourtBooking;
using NETZONE_Shared.DTOs.PayOS;
using NETZONE_Shared.DTOs.UserManagement;
using NETZONE_Shared.Models;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

[Route("api/staffactions")]
[ApiController]
[Authorize(Roles = "Admin, Employee")]
public class StaffActionsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PayController _payController;
    private readonly ILogger<StaffActionsController> _logger;
    private readonly string _returnUrl;

    public StaffActionsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        PayController payController,
        ILogger<StaffActionsController> logger,
        IConfiguration configuration)
    {
        _context = context;
        _userManager = userManager;
        _payController = payController;
        _logger = logger;
        _returnUrl = configuration["PayOS:ReturnUrl"];
    }

    [HttpPost("create-booking")]
    public async Task<IActionResult> CreateBookingForStaff([FromBody] StaffBookingRequestDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (request.BookingDate.Date < DateTime.Today || (request.BookingDate.Date == DateTime.Today && request.StartTime < DateTime.Now.TimeOfDay)) return BadRequest("Không thể đặt sân cho thời gian trong quá khứ.");
        if (request.EndTime <= request.StartTime) return BadRequest("Thời gian kết thúc phải sau thời gian bắt đầu.");
        var court = await _context.Courts.FindAsync(request.CourtId);
        if (court == null || !court.IsActive) return BadRequest("Sân không tồn tại.");
        var isConflict = await _context.CourtBookings.AnyAsync(cb => cb.CourtId == request.CourtId && cb.BookingDate.Date == request.BookingDate.Date && (cb.Status == BookingStatus.Confirmed || cb.Status == BookingStatus.Pending) && (cb.StartTime < request.EndTime && cb.EndTime > request.StartTime));
        if (isConflict) return Conflict("Khung giờ này đã có người đặt.");

        using var dbTransaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var durationInMinutes = (decimal)(request.EndTime - request.StartTime).TotalMinutes;
            var totalPrice = court.Price * (durationInMinutes / 60m);
            var courtBooking = new CourtBooking
            {
                CourtId = request.CourtId,
                UserId = null,
                BookingDate = request.BookingDate.Date,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Price = totalPrice,
                OriginalPrice = totalPrice,
                BookingTime = DateTime.UtcNow,
                Status = request.PaymentType == "cash" ? BookingStatus.Confirmed : BookingStatus.Pending
            };
            _context.CourtBookings.Add(courtBooking);
            await _context.SaveChangesAsync();

            if (request.PaymentType == "cash")
            {
                var changeDue = (request.AmountPaid ?? 0) - totalPrice;
                var transactionHistory = new TransactionHistory
                {
                    UserId = null,
                    TransactionDate = DateTime.UtcNow,
                    Amount = totalPrice,
                    Type = "CourtBookingOffline",
                    Description = $"Thanh toán tiền mặt cho đặt sân {court.Name} - SĐT: {request.CustomerPhoneNumber}",
                    PaymentMethod = "Cash",
                    Status = "Success",
                    CourtBookingId = courtBooking.Id
                };
                _context.TransactionHistories.Add(transactionHistory);
                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();
                return Ok(new { message = $"Đặt sân thành công! Tiền thối lại: {changeDue:N0} VNĐ" });
            }
            else
            {
                var returnUrlWithType = $"{_returnUrl}?type=staff-booking";
                var createPaymentRequest = new CreatePaymentLinkRequestDto { BookingId = courtBooking.Id, ReturnUrl = returnUrlWithType, CancelUrl = returnUrlWithType };
                var payosResponse = await _payController.CreatePaymentLink(createPaymentRequest);

                if (payosResponse.Result is OkObjectResult okResult)
                {
                    await dbTransaction.CommitAsync();
                    return Ok(okResult.Value);
                }
                else
                {
                    await dbTransaction.RollbackAsync();
                    return BadRequest("Lỗi khi tạo link thanh toán PayOS.");
                }
            }
        }
        catch (Exception ex)
        {
            await dbTransaction.RollbackAsync();
            return StatusCode(500, $"Lỗi hệ thống: {ex.Message}");
        }
    }


    [HttpPost("cancel-booking")]
    public async Task<IActionResult> CancelBookingByStaff([FromBody] CancelBookingRequestDto request)
    {
        // Sử dụng transaction để đảm bảo toàn vẹn dữ liệu
        using var dbTransaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Bước 1: Tìm đơn hàng bằng Id
            var booking = await _context.CourtBookings
                .Include(b => b.Court) // Lấy thêm thông tin sân để dùng trong mô tả
                .FirstOrDefaultAsync(b => b.Id == request.BookingId);

            if (booking == null)
            {
                return NotFound(new { message = "Không tìm thấy đơn đặt sân." });
            }

            // Bước 2: Kiểm tra trạng thái hiện tại của đơn hàng
            if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.Expired)
            {
                return BadRequest(new { message = "Đơn hàng này đã ở trạng thái hủy hoặc hết hạn." });
            }

            var staffId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var description = $"Đơn đặt sân #{booking.Id} tại sân {booking.Court?.Name} bị hủy bởi nhân viên (ID: {staffId}).";

            // Bước 3: Cập nhật trạng thái đơn hàng
            booking.Status = BookingStatus.Cancelled;
            booking.PayosOrderStatus = "CANCELLED_BY_STAFF"; // Ghi nhận lý do hủy

            // Bước 4: Cập nhật hoặc tạo mới TransactionHistory
            var transaction = await _context.TransactionHistories
                .FirstOrDefaultAsync(t => t.CourtBookingId == booking.Id);

            if (transaction != null)
            {
                // Nếu đã có giao dịch (ví dụ: đang Pending), thì cập nhật nó
                transaction.Status = "Cancelled";
                transaction.Description = description;
                transaction.Amount = 0; // Hủy đơn thì doanh thu bằng 0
            }
            else
            {
                // Nếu chưa có giao dịch, tạo một giao dịch mới để ghi lại việc hủy
                var newCancelTransaction = new TransactionHistory
                {
                    CourtBookingId = booking.Id,
                    UserId = booking.UserId, // Giữ lại UserId của khách hàng nếu có
                    TransactionDate = DateTime.UtcNow,
                    Amount = 0,
                    Type = "CourtBookingCancellation",
                    Description = description,
                    PaymentMethod = "System",
                    Status = "Cancelled"
                };
                _context.TransactionHistories.Add(newCancelTransaction);
            }

            // Bước 5: Lưu thay đổi và commit transaction
            await _context.SaveChangesAsync();
            await dbTransaction.CommitAsync();

            _logger.LogInformation("Đơn đặt sân (ID: {BookingId}) đã được hủy bởi nhân viên (ID: {StaffId}).", booking.Id, staffId);

            return Ok(new { message = $"Hủy thành công đơn đặt sân #{booking.Id}." });
        }
        catch (Exception ex)
        {
            await dbTransaction.RollbackAsync();
            _logger.LogError(ex, "Lỗi khi nhân viên hủy đơn đặt sân.");
            return StatusCode(500, "Đã xảy ra lỗi hệ thống khi hủy đơn đặt sân.");
        }
    }
    [HttpPost("create-customer")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequestDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var existingUser = await _userManager.FindByEmailAsync(request.Email) ?? await _context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == request.PhoneNumber);
        if (existingUser != null) return Conflict(new { message = "Email hoặc số điện thoại đã được sử dụng." });

        var newUser = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            FullName = request.FullName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var result = await _userManager.CreateAsync(newUser, request.Password);

        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(newUser, "Student");
            return Ok(new { message = $"Tạo tài khoản cho khách hàng '{request.FullName}' thành công!" });
        }
        else
        {
            var firstError = result.Errors.FirstOrDefault()?.Description ?? "Lỗi không xác định.";
            return BadRequest(new { message = $"Tạo tài khoản thất bại: {firstError}" });
        }
    }

}