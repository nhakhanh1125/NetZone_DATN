using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;

[ApiController]
[Route("api/attendance")]
public class AttendanceController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public AttendanceController(ApplicationDbContext db) => _db = db;

    public class AttendanceDto
    {
        public int ScheduleId { get; set; }
        public Guid StudentId { get; set; }
        public bool IsPresent { get; set; }
    }

    [HttpPost("mark")]
    public async Task<IActionResult> Mark([FromBody] List<AttendanceDto> data)
    {
        foreach (var item in data)
        {
            var exist = await _db.Attendances
                .FirstOrDefaultAsync(a =>
                    a.ClassScheduleId == item.ScheduleId
                    && a.StudentId == item.StudentId);

            if (exist != null)
                exist.IsPresent = item.IsPresent;
            else
                _db.Attendances.Add(new Attendance
                {
                    ClassScheduleId = item.ScheduleId,
                    StudentId = item.StudentId,
                    IsPresent = item.IsPresent
                });
        }
        await _db.SaveChangesAsync();
        return Ok();
    }
}
