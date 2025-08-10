using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "Coach")] // Chỉ những ai có vai trò "Coach" mới được truy cập
public class CoachController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public CoachController(ApplicationDbContext db) => _db = db;

    private Guid GetCurrentCoachId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET: api/coach/my-classes - Lấy danh sách các lớp được phân công
    [HttpGet("my-classes")]
    public async Task<ActionResult<IEnumerable<CoachClassDto>>> GetMyAssignedClasses()
    {
        var coachId = GetCurrentCoachId();
        var classes = await _db.CourseClasses
            .Where(cc => cc.CoachId == coachId)
            .Include(cc => cc.Course)
            .Include(cc => cc.Registrations)
            .Include(cc => cc.Patterns) // Include recurrence patterns
            .Select(cc => new CoachClassDto
            {
                ClassId = cc.Id,
                ClassName = cc.Name,
                CourseName = cc.Course.Name,
                StudentCount = cc.Registrations!.Count(),
                Status = cc.Status,
                ScheduleDays = cc.Patterns.Select(p => p.DayOfWeek).ToList() // Populate the new property
            })
            .ToListAsync();
        return Ok(classes);
    }

    // GET: api/coach/my-classes/{classId} - Lấy chi tiết một lớp học
    [HttpGet("my-classes/{classId:int}")]
    public async Task<ActionResult<CoachClassDetailsDto>> GetClassDetails(int classId)
    {
        var coachId = GetCurrentCoachId();
        var classDetails = await _db.CourseClasses
            .Where(cc => cc.Id == classId && cc.CoachId == coachId)
            .Include(cc => cc.Course)
            .Include(cc => cc.Schedules)
                .ThenInclude(s => s.Pattern) // Nối bảng để lấy thông tin giờ giấc
            .Include(cc => cc.Registrations!)
                .ThenInclude(r => r.Student)
            .Select(cc => new CoachClassDetailsDto
            {
                ClassId = cc.Id,
                ClassName = cc.Name,
                CourseName = cc.Course.Name,
                StudentCount = cc.Registrations!.Count(),
                Status = cc.Status,
                Schedules = cc.Schedules!.Select(s => new CoachScheduleDto
                {
                    ScheduleId = s.Id,
                    ScheduleDate = s.ScheduleDate,
                    StartTime = s.Pattern.StartTime, // Lấy từ Pattern
                    EndTime = s.Pattern.EndTime,     // Lấy từ Pattern
                    // So sánh ngày của lịch học (bỏ qua giờ, phút, giây) với ngày hiện tại
                    CanTakeAttendance = s.ScheduleDate.Date == DateTime.UtcNow.Date
                }).ToList(),
                Students = cc.Registrations!.Select(r => new EnrolledStudentDto
                {
                    StudentId = r.StudentId,
                    StudentName = r.Student.FullName ?? r.Student.UserName!,
                    AttendanceCount = _db.Attendances.Count(a => a.StudentId == r.StudentId && cc.Schedules.Any(s => s.Id == a.ClassScheduleId) && a.IsPresent),
                    TotalSessions = cc.Schedules!.Count()
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (classDetails == null) return NotFound("Không tìm thấy lớp học hoặc bạn không có quyền truy cập.");
        return Ok(classDetails);
    }
}