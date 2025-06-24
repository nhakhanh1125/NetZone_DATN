using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;

[ApiController]
[Route("api/schedules")]
public class ScheduleController : ControllerBase
{
    private readonly ApplicationDbContext _db;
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
}


