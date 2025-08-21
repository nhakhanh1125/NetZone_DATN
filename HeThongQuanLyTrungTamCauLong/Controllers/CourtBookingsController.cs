using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using NETZONE_Shared.DTOs.CourtBooking;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System;
using System.Threading.Tasks;

[Route("api/courtbookings")]
[ApiController]
public class CourtBookingsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CourtBookingsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpPost("calculate-price")]
    [AllowAnonymous] // Cho phép cả người dùng chưa đăng nhập cũng có thể xem giá
    public async Task<IActionResult> CalculatePrice([FromBody] BookingPriceRequestDto request)
    {
        if (request.EndTime <= request.StartTime)
        {
            return BadRequest("Thời gian kết thúc phải sau thời gian bắt đầu.");
        }

        var court = await _context.Courts.FindAsync(request.CourtId);
        if (court == null || !court.IsActive)
        {
            return BadRequest("Sân không tồn tại hoặc không hoạt động.");
        }

        // Tính toán tổng tiền
        var durationInHours = (request.EndTime - request.StartTime).TotalHours;
        var totalPrice = court.Price * (decimal)durationInHours;

        return Ok(new { TotalPrice = totalPrice });
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<CourtBooking>> CreateBooking(CourtBookingCreateRequestDto request)
    {
        if (request.BookingDate.Date < DateTime.Today || (request.BookingDate.Date == DateTime.Today && request.StartTime < DateTime.Now.TimeOfDay))
        {
            return BadRequest("Không thể đặt sân cho thời gian trong quá khứ.");
        }
        if (request.EndTime <= request.StartTime)
        {
            return BadRequest("Thời gian kết thúc phải sau thời gian bắt đầu.");
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var court = await _context.Courts.FindAsync(request.CourtId);
        if (court == null || !court.IsActive) return BadRequest("Sân không tồn tại hoặc không hoạt động.");

        var isConflict = await _context.CourtBookings
            .AnyAsync(cb => cb.CourtId == request.CourtId && cb.BookingDate.Date == request.BookingDate.Date &&
                                cb.Status != BookingStatus.Cancelled && cb.Status != BookingStatus.Expired &&
                                (cb.StartTime < request.EndTime && cb.EndTime > request.StartTime));
        if (isConflict) return Conflict("Khoảng thời gian này đã có người đặt hoặc đang chờ thanh toán.");

        using var dbTransaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var durationInHours = (request.EndTime - request.StartTime).TotalHours;
            var totalPrice = court.Price * (decimal)durationInHours;

            var courtBooking = new CourtBooking
            {
                CourtId = request.CourtId,
                UserId = user.Id,
                BookingDate = request.BookingDate.Date,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Price = totalPrice,
                OriginalPrice = totalPrice,
                BookingTime = DateTime.UtcNow,
                Status = BookingStatus.Pending
            };
            _context.CourtBookings.Add(courtBooking);
            await _context.SaveChangesAsync(); // Lưu để lấy courtBooking.Id

            var transaction = new TransactionHistory
            {
                UserId = user.Id,
                TransactionDate = DateTime.UtcNow,
                Amount = totalPrice,
                Type = "CourtBookingPending",
                Description = $"Tạo yêu cầu đặt sân {court.Name}",
                PaymentMethod = "Pending",
                CourtBookingId = courtBooking.Id
            };
            _context.TransactionHistories.Add(transaction);

            await _context.SaveChangesAsync();
            await dbTransaction.CommitAsync();

            return Ok(courtBooking);
        }
        catch (Exception)
        {
            await dbTransaction.RollbackAsync();
            return StatusCode(500, "Đã xảy ra lỗi khi tạo lượt đặt sân.");
        }
    }

    [HttpPost("lock")]
    [Authorize(Roles = "Admin, Employee")]
    public async Task<IActionResult> LockCourt([FromBody] LockCourtRequestDto request)
    {
        var court = await _context.Courts.FindAsync(request.CourtId);
        if (court == null) return BadRequest("Sân không tồn tại.");

        var conflictingBooking = await _context.CourtBookings
            .AnyAsync(cb => cb.CourtId == request.CourtId && cb.BookingDate.Date == request.Date.Date &&
                                cb.Status == BookingStatus.Confirmed &&
                                (cb.StartTime < request.EndTime && cb.EndTime > request.StartTime));
        if (conflictingBooking) return Conflict("Khung giờ này đã có người đặt và thanh toán, không thể khóa.");

        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (adminUserId == null) return Unauthorized();

        var lockBooking = new CourtBooking
        {
            CourtId = request.CourtId,
            UserId = new Guid(adminUserId),
            BookingDate = request.Date.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Status = BookingStatus.Locked,
            PayosOrderStatus = request.Reason,
            OriginalPrice = 0,
            Price = 0,
            BookingTime = DateTime.UtcNow
        };
        _context.CourtBookings.Add(lockBooking);
        await _context.SaveChangesAsync(); // Lưu để lấy lockBooking.Id

        var transaction = new TransactionHistory
        {
            UserId = new Guid(adminUserId),
            TransactionDate = DateTime.UtcNow,
            Amount = 0,
            Type = "CourtLocking",
            Description = $"Admin khóa sân {court.Name}: {request.Reason}",
            PaymentMethod = "System",
            CourtBookingId = lockBooking.Id
        };
        _context.TransactionHistories.Add(transaction);

        await _context.SaveChangesAsync();
        return Ok(new { message = "Khóa sân thành công." });
    }
}