using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs.CourtBooking;
using NETZONE_Shared.DTOs.UserManagement;
using NETZONE_Shared.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Admin, Employee")]
public class StaffActionsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public StaffActionsController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    [HttpPost("offline-booking")]
    public async Task<IActionResult> CreateOfflineBooking([FromBody] OfflineBookingRequestDto request)
    {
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
        if (court == null || !court.IsActive) return BadRequest("Sân không tồn tại hoặc không hoạt động.");

        var existingBooking = await _context.CourtBookings.AnyAsync(cb => cb.CourtId == request.CourtId && cb.BookingDate.Date == request.BookingDate.Date && cb.Status != BookingStatus.Cancelled && cb.Status != BookingStatus.Expired && (cb.StartTime < request.EndTime && cb.EndTime > request.StartTime));
        if (existingBooking) return Conflict("Khung giờ này đã có người đặt.");

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var customer = await _context.Users.FirstOrDefaultAsync(u => u.PhoneNumber == request.CustomerPhoneNumber);
            if (customer == null)
            {
                customer = new ApplicationUser
                {
                    UserName = $"{request.CustomerPhoneNumber}@netzone.guest",
                    Email = $"{request.CustomerPhoneNumber}@netzone.guest",
                    PhoneNumber = request.CustomerPhoneNumber,
                    FullName = request.CustomerFullName ?? $"Khách vãng lai - {request.CustomerPhoneNumber}",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                await _userManager.CreateAsync(customer, $"Netzone@{Guid.NewGuid()}");
                await _userManager.AddToRoleAsync(customer, "Student");
            }

            var durationInHours = (request.EndTime - request.StartTime).TotalHours;
            var totalPrice = court.Price * (decimal)durationInHours;

            var courtBooking = new CourtBooking
            {
                CourtId = request.CourtId,
                UserId = customer.Id,
                BookingDate = request.BookingDate.Date,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Price = totalPrice,
                OriginalPrice = totalPrice,
                Status = request.IsPaidNow ? BookingStatus.Confirmed : BookingStatus.Pending,
                BookingTime = DateTime.UtcNow
            };
            _context.CourtBookings.Add(courtBooking);
            await _context.SaveChangesAsync();

            var transactionHistory = new TransactionHistory
            {
                UserId = customer.Id,
                TransactionDate = DateTime.UtcNow,
                Amount = totalPrice,
                Type = "OfflineBooking",
                Description = $"{(request.IsPaidNow ? "Thanh toán" : "Ghi nợ")} đặt sân {court.Name}",
                PaymentMethod = request.IsPaidNow ? "Cash" : "Pending", // Chỉ còn Cash hoặc Pending
                CourtBookingId = courtBooking.Id
            };
            _context.TransactionHistories.Add(transactionHistory);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { message = "Tạo lượt đặt sân thành công." });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, $"Lỗi hệ thống: {ex.Message}");
        }
    }
}