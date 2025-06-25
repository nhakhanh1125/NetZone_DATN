using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using NETZONE_Shared.DTO;

[ApiController]
[Route("api/schedules")]

public class ScheduleController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ApplicationDbContext _context;
    public ScheduleController(ApplicationDbContext db) => _db = db;

    [HttpPost("generate/{classId}")]
    public async Task<IActionResult> Generate(int classId)
    {
        var cls = await _db.CourseClasses
                   .Include(c => c.Patterns)
                   .FirstOrDefaultAsync(c => c.Id == classId);
        if (cls == null) return NotFound();

        var list = new List<ClassSchedule>();
        var date = cls.StartDate.Date;
        var end = cls.EndDate.Date;
        while (date <= end)
        {
            foreach (var p in cls.Patterns)
                if (date.DayOfWeek == p.DayOfWeek)
                    list.Add(new ClassSchedule
                    {
                        CourseClassId = classId,
                        ScheduleDate = date,
                        PatternId = p.Id,
                        CoachId = cls.CoachId
                    });
            date = date.AddDays(1);
        }

        _db.ClassSchedules.AddRange(list);
        await _db.SaveChangesAsync();
        return Ok(new { generated = list.Count });
    }

    [HttpGet("{scheduleId}")]
    public async Task<IActionResult> GetForAttendance(int scheduleId)
    {
        var sched = await _db.ClassSchedules
            .Include(s => s.CourseClass)
                .ThenInclude(cc => cc.Registrations)
                    .ThenInclude(r => r.Student)
            .Include(s => s.Attendances)
            .FirstOrDefaultAsync(s => s.Id == scheduleId);
        if (sched == null) return NotFound();

        var dto = sched.CourseClass.Registrations
            .Select(r => new
            {
                ScheduleId = scheduleId,
                StudentId = r.StudentId,
                FullName = r.Student.FullName,
                IsPresent = sched.Attendances
                               .FirstOrDefault(a => a.StudentId == r.StudentId)
                               ?.IsPresent ?? false
            });
        return Ok(dto);

    }
    // Trong ScheduleController
    // GET: api/schedules/my-schedule
    [Authorize]
    [HttpGet("my-schedule")]
    public async Task<IActionResult> GetMyClassSchedule()
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
        {
            return Unauthorized("Invalid user ID in token.");
        }

        // Lấy tất cả các đăng ký lớp học của học viên
        var studentRegistrations = await _context.CourseRegistrations
            .Where(cr => cr.StudentId == studentId && cr.Status == "Approved") // Chỉ lấy các đăng ký đã được duyệt
            .Select(cr => cr.CourseClassId)
            .ToListAsync();

        if (!studentRegistrations.Any())
        {
            return Ok(new List<ClassScheduleDto>()); // Không có đăng ký nào, trả về danh sách rỗng
        }

        // Lấy tất cả ClassSchedule cho các CourseClassId mà học viên đã đăng ký
        var mySchedules = await _context.ClassSchedules
            .Where(cs => studentRegistrations.Contains(cs.CourseClassId))
            .Include(cs => cs.CourseClass)
                .ThenInclude(cc => cc.Course)
            .Include(cs => cs.Coach)
            .Include(cs => cs.Pattern) // Cần Pattern để lấy StartTime, EndTime
            .Select(cs => new ClassScheduleDto // Sử dụng lại hoặc tạo DTO mới
            {
                Id = cs.Id,
                CourseClassId = cs.CourseClassId,
                CourseClassName = cs.CourseClass.Name,
                CourseName = cs.CourseClass.Course.Name,
                ScheduleDate = cs.ScheduleDate,
                StartTime = cs.Pattern.StartTime,
                EndTime = cs.Pattern.EndTime,
                CoachName = cs.Coach != null ? cs.Coach.FullName : "N/A"
            })
            .OrderBy(cs => cs.ScheduleDate) // Sắp xếp theo ngày để dễ xem
            .ThenBy(cs => cs.StartTime)
            .ToListAsync();

        return Ok(mySchedules);
    }
}


