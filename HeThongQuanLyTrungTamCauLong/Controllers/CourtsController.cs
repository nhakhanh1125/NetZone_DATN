using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using NETZONE_Shared.DTOs.UI_UX_Court;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using System.IO;

[Route("api/[controller]")]
[ApiController]
public class CourtsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public CourtsController(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // GET: api/courts
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Court>>> GetCourts()
    {
        return await _context.Courts.ToListAsync();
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
    [HttpPost]
    public async Task<ActionResult<Court>> CreateCourt([FromForm] Court court, IFormFile? imageFile)
    {
        if (imageFile != null)
        {
            var imageUrl = await SaveImage(imageFile);
            court.ImageUrl = imageUrl;
        }
        court.IsActive = true;
        _context.Courts.Add(court);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetCourt), new { id = court.Id }, court);
    }

    // PUT: api/courts/5
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCourt(int id, [FromForm] Court court, IFormFile? imageFile)
    {
        if (id != court.Id) return BadRequest();
        var existingCourt = await _context.Courts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (existingCourt == null) return NotFound();

        existingCourt.Name = court.Name;
        existingCourt.Location = court.Location;
        existingCourt.Price = court.Price;
        existingCourt.IsActive = court.IsActive;

        if (imageFile != null)
        {
            if (!string.IsNullOrEmpty(existingCourt.ImageUrl))
            {
                DeleteImage(existingCourt.ImageUrl);
            }
            existingCourt.ImageUrl = await SaveImage(imageFile);
        }
        _context.Entry(existingCourt).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: api/courts/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourt(int id)
    {
        var court = await _context.Courts.FindAsync(id);
        if (court == null) return NotFound();
        if (!string.IsNullOrEmpty(court.ImageUrl))
        {
            DeleteImage(court.ImageUrl);
        }
        _context.Courts.Remove(court);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // GET: api/Courts/schedule
    [HttpGet("schedule")]
    public async Task<ActionResult<DailyCourtScheduleDto>> GetCourtSchedule([FromQuery] DateTime date)
    {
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
                 Location   = court.Location,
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
                    customerName = overlappingBooking.Status == BookingStatus.Locked ? overlappingBooking.PayosOrderStatus : overlappingBooking.User?.FullName;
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

    // Các phương thức hỗ trợ
    private async Task<string> SaveImage(IFormFile imageFile)
    {
        var originalFileName = Path.GetFileName(imageFile.FileName);
        var randomFileName = $"{Guid.NewGuid()}{Path.GetExtension(originalFileName)}";
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "courts");
        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
        var filePath = Path.Combine(uploadsFolder, randomFileName);
        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await imageFile.CopyToAsync(stream);
        }
        return $"/uploads/courts/{randomFileName}";
    }

    private void DeleteImage(string imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl)) return;
        var imagePath = Path.Combine(_environment.WebRootPath, imageUrl.TrimStart('/'));
        if (System.IO.File.Exists(imagePath))
        {
            System.IO.File.Delete(imagePath);
        }
    }
}