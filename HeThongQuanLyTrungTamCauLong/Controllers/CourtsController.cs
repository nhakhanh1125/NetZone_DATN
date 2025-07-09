using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using NETZONE_Shared.DTOs.UI_UX_Court;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
public class CourtsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CourtsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/courts - Lấy danh sách tất cả sân
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Court>>> GetCourts()
    {
        return await _context.Courts.ToListAsync();
    }

    // GET: api/courts/5 - Lấy một sân theo ID
    [HttpGet("{id}")]
    public async Task<ActionResult<Court>> GetCourt(int id)
    {
        var court = await _context.Courts.FindAsync(id);

        if (court == null)
        {
            return NotFound(); // Không tìm thấy sân
        }

        return court;
    }

    // POST: api/courts - Tạo một sân mới
    [HttpPost]
    public async Task<ActionResult<Court>> CreateCourt(Court court)
    {
        court.IsActive = true;
        _context.Courts.Add(court);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetCourt), new { id = court.Id }, court);
    }

    // PUT: api/courts/5 - Cập nhật một sân
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCourt(int id, Court court)
    {
        if (id != court.Id)
        {
            return BadRequest();
        }
        _context.Entry(court).State = EntityState.Modified;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!_context.Courts.Any(e => e.Id == id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }
        return NoContent();
    }

    // DELETE: api/courts/5 - Xóa một sân
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourt(int id)
    {
        var court = await _context.Courts.FindAsync(id);
        if (court == null)
        {
            return NotFound();
        }
        _context.Courts.Remove(court);
        await _context.SaveChangesAsync();
        return NoContent();
    }

   
    [HttpGet("schedule")]
    public async Task<ActionResult<DailyCourtScheduleDto>> GetCourtSchedule([FromQuery] DateTime date)
    {
        var courts = await _context.Courts
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        // SỬA 1: Lấy tất cả các trạng thái "bận" (Confirmed, Pending, Locked)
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

                // SỬA 2: Kiểm tra trạng thái để hiển thị "Booked" hoặc "Locked"
                if (overlappingBooking != null)
                {
                    if (overlappingBooking.Status == BookingStatus.Locked)
                    {
                        status = "Locked";
                        // Hiển thị lý do khóa sân thay cho tên khách hàng
                        customerName = overlappingBooking.PayosOrderStatus;
                    }
                    else // Các trạng thái còn lại (Pending, Confirmed) đều là "Booked"
                    {
                        status = "Booked";
                        customerName = overlappingBooking.User?.FullName;
                    }
                    bookingId = overlappingBooking.Id.ToString();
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