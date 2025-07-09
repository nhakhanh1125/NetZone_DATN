using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;

using NETZONE_Shared.Models;

    [ApiController]
    [Route("api/patterns")]
    public class RecurrencePatternController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        public RecurrencePatternController(ApplicationDbContext db) => _db = db;

        [HttpGet("{classId}")]
        public async Task<IActionResult> List(int classId)
        {
            var list = await _db.RecurrencePatterns
                .AsNoTracking()
                .Where(p => p.CourseClassId == classId)
                .Select(p => new RecurrencePatternDto
                {
                    Id = p.Id,
                    CourseClassId = p.CourseClassId,
                    DayOfWeek = p.DayOfWeek,
                    StartTime = p.StartTime,
                    EndTime = p.EndTime
                })
                .ToListAsync();

            return Ok(list);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateRecurrencePatternDto dto)
        {
            // Validation đơn giản
            if (!Enum.IsDefined(typeof(DayOfWeek), dto.DayOfWeek))
                return BadRequest("Invalid DayOfWeek.");

            var entity = new RecurrencePattern
            {
                CourseClassId = dto.CourseClassId,
                DayOfWeek = dto.DayOfWeek,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime
            };

            _db.RecurrencePatterns.Add(entity);
            await _db.SaveChangesAsync();

            // Trả về DTO của bản ghi vừa tạo
            var result = new RecurrencePatternDto
            {
                Id = entity.Id,
                CourseClassId = entity.CourseClassId,
                DayOfWeek = entity.DayOfWeek,
                StartTime = entity.StartTime,
                EndTime = entity.EndTime
            };

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, result);
        }

        [HttpGet("item/{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var p = await _db.RecurrencePatterns
                .AsNoTracking()
                .FirstOrDefaultAsync(pat => pat.Id == id);

            if (p == null) return NotFound();

            var dto = new RecurrencePatternDto
            {
                Id = p.Id,
                CourseClassId = p.CourseClassId,
                DayOfWeek = p.DayOfWeek,
                StartTime = p.StartTime,
                EndTime = p.EndTime
            };
            return Ok(dto);
        }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        // 1) Tìm pattern
        var pattern = await _db.RecurrencePatterns.FindAsync(id);
        if (pattern == null)
            return NotFound();

        // 2) Lấy tất cả schedules dùng pattern này
        var schedules = await _db.ClassSchedules
                                 .Where(cs => cs.PatternId == id)
                                 .ToListAsync();

        // 3) Lấy tất cả bookings liên quan (nếu có)
        var bookingIds = schedules
                            .Where(s => s.CourtBookingId != 0)
                            .Select(s => s.CourtBookingId)
                            .ToList();

        var bookings = await _db.CourtBookings
                                .Where(b => bookingIds.Contains(b.Id))
                                .ToListAsync();

        // 4) Xoá hết bookings, sau đó xoá schedules
        if (bookings.Any())
            _db.CourtBookings.RemoveRange(bookings);

        if (schedules.Any())
            _db.ClassSchedules.RemoveRange(schedules);

        // 5) Cuối cùng xoá pattern
        _db.RecurrencePatterns.Remove(pattern);

        await _db.SaveChangesAsync();
        return NoContent();
    }

}

