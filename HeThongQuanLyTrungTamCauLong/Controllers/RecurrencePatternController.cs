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
        // 1) Validation cơ bản DayOfWeek
        if (!Enum.IsDefined(typeof(DayOfWeek), dto.DayOfWeek))
            return BadRequest("Invalid DayOfWeek.");

        // 2) Kiểm tra khung giờ hợp lệ: từ 05:00 đến 20:00
        var minTime = TimeSpan.FromHours(5);   // 05:00
        var maxTime = TimeSpan.FromHours(20);  // 20:00

        if (dto.StartTime < minTime || dto.StartTime > maxTime)
            return BadRequest("Thời gian phải nằm trong khoảng 05:00–20:00.");

        if (dto.EndTime < minTime || dto.EndTime > maxTime)
            return BadRequest("thời gian phải nằm trong khoảng 05:00–20:00.");

        // 3) Đảm bảo EndTime > StartTime
        if (dto.EndTime <= dto.StartTime)
            return BadRequest("EndTime phải lớn hơn StartTime.");

        // (Tuỳ chọn) 4) Check duplicate pattern cùng Class và khung giờ
        bool exists = await _db.RecurrencePatterns.AnyAsync(p =>
            p.CourseClassId == dto.CourseClassId &&
            p.DayOfWeek == dto.DayOfWeek &&
            p.StartTime == dto.StartTime &&
            p.EndTime == dto.EndTime);
        if (exists)
            return BadRequest("Mẫu lịch này đã tồn tại.");

        // 5) Tạo entity và lưu
        var entity = new RecurrencePattern
        {
            CourseClassId = dto.CourseClassId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime
        };

        _db.RecurrencePatterns.Add(entity);
        await _db.SaveChangesAsync();

        // 6) Trả về DTO của bản ghi vừa tạo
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
            return NotFound($"Pattern với Id = {id} không tồn tại.");

        // 2) Lấy tất cả schedules dùng pattern này
        var schedules = await _db.ClassSchedules
                                 .Where(cs => cs.PatternId == id)
                                 .ToListAsync();

        // Nếu không có schedule nào thì chỉ xóa pattern
        if (!schedules.Any())
        {
            _db.RecurrencePatterns.Remove(pattern);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // 3) Xác định danh sách ClassSchedule Id để xóa attendances
        var scheduleIds = schedules.Select(s => s.Id).ToList();

        // 4) Lấy và xóa tất cả attendances liên quan
        var attendances = await _db.Attendances
                                   .Where(a => scheduleIds.Contains(a.ClassScheduleId))
                                   .ToListAsync();
        if (attendances.Any())
            _db.Attendances.RemoveRange(attendances);

        // 5) Lấy các CourtBooking liên quan qua ClassSchedules (nếu có)
        var bookingIds = schedules
                            .Where(s => s.CourtBookingId != 0)
                            .Select(s => s.CourtBookingId)
                            .ToList();
        var bookings = await _db.CourtBookings
                                .Where(b => bookingIds.Contains(b.Id))
                                .ToListAsync();
        if (bookings.Any())
            _db.CourtBookings.RemoveRange(bookings);

        // 6) Xóa hết schedules
        _db.ClassSchedules.RemoveRange(schedules);

        // 7) Cuối cùng xóa pattern
        _db.RecurrencePatterns.Remove(pattern);

        // 8) Lưu thay đổi
        await _db.SaveChangesAsync();

        return NoContent();
    }


}

