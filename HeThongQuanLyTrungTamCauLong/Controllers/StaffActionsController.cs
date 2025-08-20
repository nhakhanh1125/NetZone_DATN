using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Controllers;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs.CourtBooking;
using NETZONE_Shared.DTOs.PayOS;
using NETZONE_Shared.DTOs.UserManagement;
using NETZONE_Shared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

[Route("api/staffactions")]
[ApiController]
[Authorize(Roles = "Admin, Employee")]
public class StaffActionsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly PayController _payController;

    public StaffActionsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        PayController payController)
    {
        _context = context;
        _userManager = userManager;
        _payController = payController;
    }

    [HttpPost("create-booking")]
    public async Task<IActionResult> CreateBookingForStaff([FromBody] StaffBookingRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (request.BookingDate.Date < DateTime.Today ||
           (request.BookingDate.Date == DateTime.Today && request.StartTime < DateTime.Now.TimeOfDay))
        {
            return BadRequest("Không thể đặt sân cho thời gian trong quá khứ.");
        }
        if (request.EndTime <= request.StartTime)
        {
            return BadRequest("Thời gian kết thúc phải sau thời gian bắt đầu.");
        }

        var court = await _context.Courts.FindAsync(request.CourtId);
        if (court == null || !court.IsActive)
        {
            return BadRequest("Sân không tồn tại hoặc không hoạt động.");
        }

        var isConflict = await _context.CourtBookings
            .AnyAsync(cb => cb.CourtId == request.CourtId && cb.BookingDate.Date == request.BookingDate.Date &&
                            (cb.Status == BookingStatus.Confirmed || cb.Status == BookingStatus.Pending) &&
                            (cb.StartTime < request.EndTime && cb.EndTime > request.StartTime));
        if (isConflict)
        {
            return Conflict("Khung giờ này đã có người đặt hoặc đang chờ thanh toán.");
        }

        using var dbTransaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // BỎ qua việc tìm kiếm hoặc tạo tài khoản. UserId sẽ luôn là NULL.
            var durationInMinutes = (decimal)(request.EndTime - request.StartTime).TotalMinutes;
            var totalPrice = court.Price * (durationInMinutes / 60m);

            var courtBooking = new CourtBooking
            {
                CourtId = request.CourtId,
                UserId = null, // UserId được gán là NULL
                BookingDate = request.BookingDate.Date,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Price = totalPrice,
                OriginalPrice = totalPrice,
                BookingTime = DateTime.UtcNow,
                
            };

            if (request.PaymentType == "cash")
            {
                courtBooking.Status = BookingStatus.Confirmed;
            }
            else // "payos"
            {
                courtBooking.Status = BookingStatus.Pending;
            }

            _context.CourtBookings.Add(courtBooking);
            await _context.SaveChangesAsync();

            // Xử lý thanh toán
            if (request.PaymentType == "cash")
            {
                if (!request.AmountPaid.HasValue || request.AmountPaid < totalPrice)
                {
                    await dbTransaction.RollbackAsync();
                    return BadRequest("Số tiền khách đưa không đủ.");
                }
                var changeDue = request.AmountPaid.Value - totalPrice;

                var transactionHistory = new TransactionHistory
                {
                    UserId = null,
                    TransactionDate = DateTime.UtcNow,
                    Amount = totalPrice,
                    Type = "CourtBookingOffline",
                    Description = $"Thanh toán tiền mặt cho đặt sân {court.Name} - SĐT: {request.CustomerPhoneNumber}",
                    PaymentMethod = "Cash",
                    CourtBookingId = courtBooking.Id
                };
                _context.TransactionHistories.Add(transactionHistory);
                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();

                return Ok(new
                {
                    message = $"Đặt sân thành công! Tiền thối lại: {changeDue:N0} VNĐ"
                });
            }
            else  // Thanh toán qua PayOS
            {
                var createPaymentRequest = new CreatePaymentLinkRequestDto { BookingId = courtBooking.Id };
                var payosResponse = await _payController.CreatePaymentLink(createPaymentRequest);

                if (payosResponse.Result is OkObjectResult okResult)
                {
                    var paymentResult = okResult.Value as CreatePaymentLinkResponseDto;
                    await dbTransaction.CommitAsync();
                    // Sửa lỗi: Trả về kết quả PayOS trực tiếp cho frontend
                    return Ok(paymentResult);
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
    [HttpPost("create-customer")]
public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequestDto request)
{
    if (!ModelState.IsValid)
    {
        return BadRequest(ModelState);
    }

    // Kiểm tra xem email hoặc số điện thoại đã tồn tại chưa
    var existingUser = await _userManager.FindByEmailAsync(request.Email) ?? 
                       await _context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == request.PhoneNumber);

    if (existingUser != null)
    {
        return Conflict(new { message = "Email hoặc số điện thoại đã được sử dụng." });
    }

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
        // Gán vai trò "Student" cho khách hàng mới
        await _userManager.AddToRoleAsync(newUser, "Student");
        return Ok(new { message = $"Tạo tài khoản cho khách hàng '{request.FullName}' thành công!" });
    }
    else
    {
        // Lấy lỗi đầu tiên và trả về
        var firstError = result.Errors.FirstOrDefault()?.Description ?? "Lỗi không xác định.";
        return BadRequest(new { message = $"Tạo tài khoản thất bại: {firstError}" });
    }
}
}
