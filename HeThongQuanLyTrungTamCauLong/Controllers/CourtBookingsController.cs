using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using NETZONE_Shared.DTOs.CourtBooking;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

[Route("api/[controller]")]
[ApiController]
public class CourtBookingsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CourtBookingsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    
    // POST: api/CourtBookings - Tạo booking ban đầu (trạng thái Pending)
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<int>> CreateCourtBooking(CourtBookingCreateRequestDto request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Unauthorized("Người dùng chưa đăng nhập.");
        }

        var court = await _context.Courts.FindAsync(request.CourtId);
        if (court == null || !court.IsActive)
        {
            return BadRequest("Sân không tồn tại hoặc không hoạt động.");
        }

        var existingBooking = await _context.CourtBookings
            .Where(cb => cb.CourtId == request.CourtId &&
                         cb.BookingDate.Date == request.BookingDate.Date &&
                         cb.Status != BookingStatus.Cancelled &&
                         cb.Status != BookingStatus. Expired && // Thêm kiểm tra trạng thái EXPIRED của PayOS
                         (cb.StartTime < request.EndTime && cb.EndTime > request.StartTime))
            .FirstOrDefaultAsync();

        if (existingBooking != null)
        {
            return Conflict("Khoảng thời gian này đã có người đặt.");
        }

        var durationInHours = (request.EndTime - request.StartTime).TotalHours;
        var totalPrice = court.Price * (decimal)durationInHours;

        var courtBooking = new CourtBooking
        {
            CourtId = request.CourtId,
            UserId = user.Id,
            BookingDate = request.BookingDate.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            OriginalPrice = totalPrice,
            Price = totalPrice,
            BookingTime = DateTime.UtcNow,
            Status = BookingStatus.Pending // Mặc định là Pending, chờ thanh toán PayOS
        };

        _context.CourtBookings.Add(courtBooking);
        await _context.SaveChangesAsync();

        return Ok(courtBooking.Id); // Trả về ID booking
    }
    [HttpPost("lock")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới có quyền gọi API này
    public async Task<IActionResult> LockCourt([FromBody] LockCourtRequestDto request)
    {
        var court = await _context.Courts.FindAsync(request.CourtId);
        if (court == null)
        {
            return BadRequest("Sân không tồn tại.");
        }

        // Kiểm tra xem khung giờ này có bị trùng với một booking đã Confirmed không
        var conflictingBooking = await _context.CourtBookings
            .AnyAsync(cb => cb.CourtId == request.CourtId &&
                             cb.BookingDate.Date == request.Date.Date &&
                             cb.Status == BookingStatus.Confirmed &&
                             (cb.StartTime < request.EndTime && cb.EndTime > request.StartTime));

        if (conflictingBooking)
        {
            return Conflict("Khung giờ này đã có người đặt và thanh toán, không thể khóa.");
        }

        var adminUser = await _userManager.GetUserAsync(User);

        var lockBooking = new CourtBooking
        {
            CourtId = request.CourtId,
            // Dùng tài khoản của Admin đã thực hiện khóa sân
            UserId = adminUser.Id,
            BookingDate = request.Date.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Status = BookingStatus.Locked, // Trạng thái mới
                                           // Dùng trường Price hoặc tạo trường mới để lưu lý do
            OriginalPrice = 0,
            Price = 0,
            PayosOrderStatus = request.Reason, // Tận dụng trường này để lưu lý do
            BookingTime = DateTime.UtcNow
        };

        _context.CourtBookings.Add(lockBooking);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Khóa sân thành công." });
    }   
}