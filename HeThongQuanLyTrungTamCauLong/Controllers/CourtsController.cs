using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data; // Thay bằng namespace DbContext của bạn
using NETZONE_Shared.Models;
using NETZONE_Shared.DTOs.UI_UX_Court;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NETZONE_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CourtsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;


        public CourtsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/courts
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Court>>> GetCourts()
        {
            return await _context.Courts.OrderBy(c => c.Name).ToListAsync();
        }

        // GET: api/courts/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Court>> GetCourt(int id)
        {
            var court = await _context.Courts.FindAsync(id);
            if (court == null)
            {
                return NotFound();
            }
            return court;
        }

        // POST: api/courts
        // Đã đơn giản hóa, không còn dùng DTO hay [FromForm]
        [HttpPost]
        public async Task<ActionResult<Court>> CreateCourt([FromBody] Court court)
        {
            _context.Courts.Add(court);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetCourt), new { id = court.Id }, court);
        }

        // PUT: api/courts/5
        // Đã sửa lại theo đúng chuẩn Entity Framework Core
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCourt(int id, [FromBody] Court court)
        {
            if (id != court.Id)
            {
                return BadRequest("ID không khớp.");
            }

            _context.Entry(court).State = EntityState.Modified;

            try
            {
                // Lệnh quan trọng nhất để lưu thay đổi vào database
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Bắt lỗi trong trường hợp đối tượng này đã bị xóa bởi một người khác
                if (!CourtExists(id))
                {
                    return NotFound();
                }
                else
                {
                    // Nếu có lỗi xung đột khác, ném lại lỗi để xử lý ở tầng cao hơn
                    throw;
                }
            }

            return NoContent(); // Trả về 204 No Content khi cập nhật thành công
        }

        // Thêm phương thức private này vào cuối class CourtsController để kiểm tra sự tồn tại của Court
        private bool CourtExists(int id)
        {
            return _context.Courts.Any(e => e.Id == id);
        }

        // DELETE: api/courts/5
        // Đã đơn giản hóa, không còn xóa ảnh
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCourt(int id)
        {
            var court = await _context.Courts.FindAsync(id);
            if (court == null) return NotFound();

            _context.Courts.Remove(court);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // GET: api/Courts/schedule (Giữ nguyên, không thay đổi)
        [HttpGet("schedule")]
        public async Task<ActionResult<DailyCourtScheduleDto>> GetCourtSchedule([FromQuery] DateTime date)
        {
            // ... (Giữ nguyên logic của bạn ở đây)
            var courts = await _context.Courts
               .Where(c => c.IsActive)  
               .OrderBy(c => c.Name)
               .ToListAsync();

            var bookings = await _context.CourtBookings
                .Include(cb => cb.User)
                .Where(cb => cb.BookingDate.Date == date.Date &&
                               (cb.Status == BookingStatus.Confirmed ||
                                cb.Status == BookingStatus.Pending ||
                                cb.Status == BookingStatus.Locked))
                .ToListAsync();

            var dailySchedule = new DailyCourtScheduleDto
            {
                Date = date,
                Courts = new List<CourtScheduleDto>()
            };

            var timeSlots = new List<(TimeSpan Start, TimeSpan End)>();
            for (int hour = 6; hour < 24; hour++)
            {
                timeSlots.Add((new TimeSpan(hour, 0, 0), new TimeSpan(hour, 30, 0)));
                timeSlots.Add((new TimeSpan(hour, 30, 0), new TimeSpan(hour + 1, 0, 0)));
            }

            foreach (var court in courts)
            {
                var courtSchedule = new CourtScheduleDto
                {
                    CourtId = court.Id,
                    CourtName = court.Name,
                    Location = court.Location,
                    Price = court.Price,
                    Schedule = new List<TimeSlotStatus>()
                };

                foreach (var slot in timeSlots)
                {
                    string status = "Empty";
                    string? bookingId = null;
                    string? customerName = null;

                    var overlappingBooking = bookings.FirstOrDefault(b =>
                        b.CourtId == court.Id &&
                        b.StartTime < slot.End && b.EndTime > slot.Start
                    );

                    if (overlappingBooking != null)
                    {
                        status = overlappingBooking.Status == BookingStatus.Locked ? "Locked" : "Booked";
                        customerName = overlappingBooking.Status == BookingStatus.Locked ? "Sân được khóa" : overlappingBooking.User?.FullName;
                        bookingId = overlappingBooking.Id.ToString();
                    }
                    else if (date.Date < DateTime.Today || (date.Date == DateTime.Today && slot.Start < DateTime.Now.TimeOfDay))
                    {
                        status = "Locked";
                        customerName = "Đã qua giờ";
                    }

                    courtSchedule.Schedule.Add(new TimeSlotStatus
                    {
                        StartTime = slot.Start,
                        EndTime = slot.End,
                        Status = status,
                        BookingId = bookingId,
                        CustomerName = customerName
                    });
                }
                dailySchedule.Courts.Add(courtSchedule);
            }

            return Ok(dailySchedule);
        }
    }
}