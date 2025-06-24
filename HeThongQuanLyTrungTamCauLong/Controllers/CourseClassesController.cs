using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;

namespace NETZONE_BackEnd.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CourseClassesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CourseClassesController(ApplicationDbContext context)
        {
            _context = context;
        }
        // Trong CourseClassController.cs hoặc tạo ClassScheduleController.cs
        [HttpGet("{classId}/schedules")]
        public async Task<ActionResult<IEnumerable<ClassScheduleDto>>> GetClassSchedulesByClassId(int classId)
        {
            var classSchedules = await _context.ClassSchedules
                .Where(cs => cs.CourseClassId == classId)
                .Include(cs => cs.Pattern) // Bao gồm Pattern để lấy StartTime và EndTime
                .Include(cs => cs.Coach)   // Bao gồm Coach để lấy tên coach
                .Select(cs => new ClassScheduleDto
                {
                    Id = cs.Id,
                    CourseClassId = cs.CourseClassId,
                    ScheduleDate = cs.ScheduleDate,
                    StartTime = cs.Pattern.StartTime,
                    EndTime = cs.Pattern.EndTime,
                    CoachName = cs.Coach != null ? $"{cs.Coach.FullName} " : "N/A"
                })
                .ToListAsync();

            if (!classSchedules.Any())
            {
                return NotFound($"No schedules found for CourseClass with ID {classId}.");
            }

            return Ok(classSchedules);
        }
        // Trong NETZONE_BackEnd/Controllers/CourseClassesController.cs
        // (Giả sử bạn có quyền truy cập vào _context và có thể bao gồm các thuộc tính điều hướng)

        [HttpGet]
        public async Task<IActionResult> GetCourseClasses()
        {
            var courseClasses = await _context.CourseClasses
                                            .Include(cc => cc.Course) // Đảm bảo bao gồm Course để lấy Course.Name
                                            .Include(cc => cc.Coach)  // Đảm bảo bao gồm Coach để lấy Coach.FullName
                                            .Select(cc => new CourseClassDto // Chuyển đổi sang DTO
                                            {
                                                Id = cc.Id,
                                                Name = cc.Name,
                                                CoachId = cc.CoachId,
                                                CoachName = cc.Coach.FullName, // Ánh xạ FullName từ Coach
                                                CourseId = cc.CourseId,
                                                CourseName = cc.Course.Name,   // Ánh xạ Name từ Course
                                                Capacity = cc.Capacity,
                                                RegistrationStart = cc.RegistrationStart,
                                                RegistrationEnd = cc.RegistrationEnd,
                                                StartDate = cc.StartDate,
                                                EndDate = cc.EndDate,
                                                Status = cc.Status
                                            })
                                            .ToListAsync();
            return Ok(courseClasses);
        }
        [HttpPost]
        public async Task<IActionResult> CreateCourseClass([FromBody] CourseClassCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var courseClass = new CourseClass
            {
                Name = dto.Name,
                CourseId = dto.CourseId,
                CoachId = dto.CoachId,
                Capacity = dto.Capacity,
                RegistrationStart = dto.RegistrationStart,
                RegistrationEnd = dto.RegistrationEnd,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Status = dto.Status
            };

            _context.CourseClasses.Add(courseClass);
            await _context.SaveChangesAsync();

            return Ok(courseClass);
        }

        // GET: api/CourseClasses/5
        [HttpGet("{id}")]
        public async Task<ActionResult<CourseClass>> GetCourseClass(int id)
        {
            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Coach)
                .FirstOrDefaultAsync(cc => cc.Id == id);

            if (courseClass == null)
            {
                return NotFound();
            }

            return courseClass;
        }

      
        // PUT: api/CourseClasses/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutCourseClass(int id, CourseClass courseClass)
        {
            if (id != courseClass.Id)
            {
                return BadRequest();
            }

            _context.Entry(courseClass).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseClassExists(id))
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

        // PUT: api/CourseClasses/5/cancel
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelCourseClass(int id)
        {
            var courseClass = await _context.CourseClasses.FindAsync(id);
            if (courseClass == null)
            {
                return NotFound();
            }

            courseClass.Status = "Cancelled";
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/CourseClasses/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCourseClass(int id)
        {
            var courseClass = await _context.CourseClasses.FindAsync(id);
            if (courseClass == null)
            {
                return NotFound();
            }

            _context.CourseClasses.Remove(courseClass);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool CourseClassExists(int id)
        {
            return _context.CourseClasses.Any(e => e.Id == id);
        }
    }
}
