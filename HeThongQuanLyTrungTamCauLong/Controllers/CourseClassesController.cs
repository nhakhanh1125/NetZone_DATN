using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity; // Cần cho IdentityUserRole
using System; // Cần cho Guid
using System.Security.Claims;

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
        [HttpGet("details/{id}")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<CourseClassDetailsDto>> GetClassDetails(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            // Kiểm tra bảo mật: Đảm bảo sinh viên này đã đăng ký lớp học đang được yêu cầu.
            var isRegistered = await _context.CourseRegistrations
                .AnyAsync(r => r.StudentId == studentId && r.CourseClassId == id && r.Status == "Approved");

            if (!isRegistered)
            {
                return Forbid("Bạn không có quyền xem thông tin lớp học này.");
            }

            var classDetails = await _context.CourseClasses
                .Where(cc => cc.Id == id)
                .Select(cc => new CourseClassDetailsDto
                {
                    CourseClassId = cc.Id,
                    CourseClassName = cc.Name,
                    CourseName = cc.Course.Name,
                    CourseDescription = cc.Course.Description,
                    CourseImageUrl = cc.Course.ImageUrl,
                    CoachName = cc.Coach.FullName,
                    CoachAvatarUrl = cc.Coach.AvatarUrl, // Lấy ảnh đại diện của HLV
                    StartDate = cc.StartDate,
                    EndDate = cc.EndDate,
                    Status = cc.Status, // Lấy trực tiếp trạng thái từ CSDL
                    Lessons = cc.Schedules
                        .OrderBy(s => s.ScheduleDate)
                        .ThenBy(s => s.Pattern.StartTime)
                        .Select(s => new LessonDetailsDto1
                        {
                            ScheduleDate = s.ScheduleDate,
                            StartTime = s.StartTime,
                            EndTime = s.EndTime,
                            CourtName = s.Court.Name,
                            CourtLocation = s.Court.Location,
                            // Lấy trạng thái điểm danh của sinh viên hiện tại cho buổi học này
                            IsPresent = s.Attendances
                                         .Where(a => a.StudentId == studentId)
                                         .Select(a => (bool?)a.IsPresent)
                                         .FirstOrDefault(),
                            // Lấy nhận xét của HLV cho buổi học này
                            LessonComment = s.LessonComments.Select(lc => lc.Content).FirstOrDefault()
                        }).ToList()
                })
                .FirstOrDefaultAsync();

            if (classDetails == null)
            {
                return NotFound("Không tìm thấy lớp học.");
            }

            return Ok(classDetails);
        }
        [HttpGet("my-classes")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<IEnumerable<StudentClassDto>>> GetMyRegisteredClasses()
        {
            // Lấy ID người dùng từ token
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            var today = DateTime.UtcNow.Date;

            // Lấy các lớp học mà sinh viên đã đăng ký và được duyệt
            var classes = await _context.CourseRegistrations
                .Where(r => r.StudentId == studentId && r.Status == "Approved")
                .Include(r => r.CourseClass)
                    .ThenInclude(cc => cc.Course) // Để lấy tên, ảnh khóa học
                .Include(r => r.CourseClass)
                    .ThenInclude(cc => cc.Coach) // Để lấy tên HLV
                .Select(r => new StudentClassDto
                {
                    CourseClassId = r.CourseClassId,
                    CourseClassName = r.CourseClass.Name,
                    CourseName = r.CourseClass.Course.Name,
                    CourseImageUrl = r.CourseClass.Course.ImageUrl, // Lấy URL hình ảnh
                    CoachName = r.CourseClass.Coach != null ? r.CourseClass.Coach.FullName : "Chưa có HLV",
                    CourseId = r.CourseClass.CourseId,
                    // Xác định trạng thái lớp học dựa trên ngày bắt đầu và kết thúc
                    Status = r.CourseClass.EndDate < today
                                ? "Completed"
                                : (r.CourseClass.StartDate > today ? "Upcoming" : "Ongoing")
                })
                .ToListAsync();

            if (classes == null || !classes.Any())
            {
                // Trả về danh sách rỗng là hợp lệ, không phải lỗi NotFound
                return Ok(new List<StudentClassDto>());
            }

            return Ok(classes);
        }
        // GET: api/CourseClasses/{classId}/schedules
        [HttpGet("{classId}/schedules")]
        [Authorize(Roles = "Admin,Coach,Student,Employee")]
        public async Task<ActionResult<IEnumerable<ClassScheduleDto>>> GetClassSchedulesByClassId(int classId)
        {
            var classSchedules = await _context.ClassSchedules
                .Where(cs => cs.CourseClassId == classId)
                .Include(cs => cs.Pattern)
                .Include(cs => cs.Coach)
                .Select(cs => new ClassScheduleDto
                {
                    Id = cs.Id,
                    CourseClassId = cs.CourseClassId,
                    CourseClassName = cs.CourseClass.Name,
                    CourseName = cs.CourseClass.Course != null ? cs.CourseClass.Course.Name : "N/A",
                    ScheduleDate = cs.ScheduleDate,
                    StartTime = cs.Pattern.StartTime,
                    EndTime = cs.Pattern.EndTime,
                    CoachId = cs.CoachId,
                    CoachName = cs.Coach != null ? cs.Coach.FullName : "N/A",
             
                })
                .OrderBy(cs => cs.ScheduleDate)
                .ThenBy(cs => cs.StartTime)
                .ToListAsync();

            if (!classSchedules.Any())
            {
                return NotFound($"Không tìm thấy lịch học nào cho Lớp học với ID {classId}.");
            }

            return Ok(classSchedules);
        }

        // GET: api/CourseClasses
        [HttpGet]
        [Authorize(Roles = "Student,Admin,Coach,Employee")]
        public async Task<IActionResult> GetCourseClasses()
        {
            var courseClasses = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Coach)
                .Include(cc => cc.Registrations)
                .Include(cc => cc.Patterns)
                .Select(cc => new CourseClassDto
                {
                    Id = cc.Id,
                    Name = cc.Name,
                    CoachId = cc.CoachId,
                    CoachName = cc.Coach != null ? cc.Coach.FullName : "N/A",
                    CourseId = cc.CourseId,
                    CourseName = cc.Course != null ? cc.Course.Name : "N/A",
                    Capacity = cc.Capacity,
                    RegisteredCount = cc.Registrations.Count(r => r.Status == "Approved"),
                    CourseDurationMonths = cc.Course.DurationMonths,
                    RegistrationStart = cc.RegistrationStart,
                    RegistrationEnd = cc.RegistrationEnd,
                    StartDate = cc.StartDate,
                    EndDate = cc.EndDate,
                    SessionsPerWeek = cc.SessionsPerWeek,
                    TimeSlot = cc.TimeSlot,
                    Status = cc.Status
                })
                .ToListAsync();
            return Ok(courseClasses);
        }

        // POST: api/CourseClasses
        [HttpPost]
        [Authorize(Roles = "Admin")] // CHỈ ADMIN MỚI ĐƯỢC TẠO LỚP HỌC
        public async Task<IActionResult> CreateCourseClass([FromBody] CourseClassCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // SỬA ĐỔI CÁCH KIỂM TRA VAI TRÒ COACH
            var coachRoleExists = await _context.UserRoles
                .Where(ur => ur.UserId == dto.CoachId) // Lọc theo UserId
                .Join(_context.Roles,                  // Join với bảng Roles
                      userRole => userRole.RoleId,
                      role => role.Id,
                      (userRole, role) => role.Name)   // Chọn tên vai trò
                .AnyAsync(roleName => roleName == "Coach"); // Kiểm tra xem có vai trò "Coach" không

            if (!coachRoleExists) return BadRequest("ID Huấn luyện viên không hợp lệ hoặc không phải là Huấn luyện viên.");

            var courseExists = await _context.Courses.AnyAsync(c => c.Id == dto.CourseId);
            if (!courseExists) return BadRequest("ID Khóa học không hợp lệ.");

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

            var createdCourseClass = await _context.CourseClasses
                                                    .Include(cc => cc.Course)
                                                    .Include(cc => cc.Coach)
                                                    .Where(cc => cc.Id == courseClass.Id)
                                                    .Select(cc => new CourseClassDto
                                                    {
                                                        Id = cc.Id,
                                                        Name = cc.Name,
                                                        CoachId = cc.CoachId,
                                                        CoachName = cc.Coach.FullName,
                                                        CourseId = cc.CourseId,
                                                        CourseName = cc.Course.Name,
                                                        Capacity = cc.Capacity,
                                                        RegistrationStart = cc.RegistrationStart,
                                                        RegistrationEnd = cc.RegistrationEnd,
                                                        StartDate = cc.StartDate,
                                                        EndDate = cc.EndDate,
                                                        Status = cc.Status
                                                    })
                                                    .FirstOrDefaultAsync();

            return CreatedAtAction(nameof(GetCourseClass), new { id = createdCourseClass.Id }, createdCourseClass);
        }

        // GET: api/CourseClasses/5
        [HttpGet("{id}")]
        [Authorize(Roles = "Student,Admin,Coach,Employee")]
        public async Task<ActionResult<CourseClassDto>> GetCourseClass(int id)
        {
            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Coach)
                .FirstOrDefaultAsync(cc => cc.Id == id);

            if (courseClass == null)
            {
                return NotFound("Không tìm thấy lớp học.");
            }

            var courseClassDto = new CourseClassDto
            {
                Id = courseClass.Id,
                Name = courseClass.Name,
                CoachId = courseClass.CoachId,
                CoachName = courseClass.Coach != null ? courseClass.Coach.FullName : "N/A",
                CourseId = courseClass.CourseId,
                CourseName = courseClass.Course != null ? courseClass.Course.Name : "N/A",
                Capacity = courseClass.Capacity,
                RegistrationStart = courseClass.RegistrationStart,
                RegistrationEnd = courseClass.RegistrationEnd,
                StartDate = courseClass.StartDate,
                EndDate = courseClass.EndDate,
                       SessionsPerWeek = courseClass.SessionsPerWeek,
                TimeSlot = courseClass.TimeSlot,
                Status = courseClass.Status
            };

            return Ok(courseClassDto);
        }

        // PUT: api/CourseClasses/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Coach")]
        public async Task<IActionResult> PutCourseClass(int id, [FromBody] CourseClassDto courseClassDto)
        {
            if (id != courseClassDto.Id)
            {
                return BadRequest("ID không khớp.");
            }

            if (!ModelState.IsValid) return BadRequest(ModelState);

            var courseClass = await _context.CourseClasses.FindAsync(id);
            if (courseClass == null) return NotFound("Không tìm thấy lớp học.");

     
            var coachRoleExists = await _context.UserRoles
                .Where(ur => ur.UserId == courseClassDto.CoachId) // Lọc theo UserId
                .Join(_context.Roles,                  // Join với bảng Roles
                      userRole => userRole.RoleId,
                      role => role.Id,
                      (userRole, role) => role.Name)   // Chọn tên vai trò
                .AnyAsync(roleName => roleName == "Coach"); // Kiểm tra xem có vai trò "Coach" không

            if (!coachRoleExists) return BadRequest("ID Huấn luyện viên không hợp lệ hoặc không phải là Huấn luyện viên.");

            var courseExists = await _context.Courses.AnyAsync(c => c.Id == courseClassDto.CourseId);
            if (!courseExists) return BadRequest("ID Khóa học không hợp lệ.");

            courseClass.Name = courseClassDto.Name;
            courseClass.CourseId = courseClassDto.CourseId;
            courseClass.CoachId = courseClassDto.CoachId;
            courseClass.Capacity = courseClassDto.Capacity;
            courseClass.RegistrationStart = courseClassDto.RegistrationStart;
            courseClass.RegistrationEnd = courseClassDto.RegistrationEnd;
            courseClass.StartDate = courseClassDto.StartDate;
            courseClass.EndDate = courseClassDto.EndDate;
            courseClass.Status = courseClassDto.Status;
            courseClass.SessionsPerWeek = courseClassDto.SessionsPerWeek;
            courseClass.TimeSlot = courseClassDto.TimeSlot;

            _context.Entry(courseClass).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseClassExists(id))
                {
                    return NotFound("Lớp học đã bị xóa bởi người khác.");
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
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CancelCourseClass(int id)
        {
            var courseClass = await _context.CourseClasses.FindAsync(id);
            if (courseClass == null)
            {
                return NotFound("Không tìm thấy lớp học.");
            }

            courseClass.Status = "Cancelled";
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/CourseClasses/5
   

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCourseClass(int id)
        {
            var courseClass = await _context.CourseClasses.FindAsync(id);
            if (courseClass == null)
            {
                return NotFound();
            }

            // KIỂM TRA QUAN TRỌNG: Kiểm tra xem có học viên nào đã được duyệt hoặc đã thanh toán chưa
            var hasActiveRegistrations = await _context.CourseRegistrations
                .AnyAsync(r => r.CourseClassId == id && (r.Status == "Approved" || r.Status == "Paid"));

            if (hasActiveRegistrations)
            {
                // Nếu có, trả về lỗi và không cho xóa
                return BadRequest("Không thể xóa lớp học này vì đã có học viên được duyệt hoặc đã thanh toán. Vui lòng hủy các đơn đăng ký liên quan trước.");
            }

            // Nếu không có học viên, tiến hành xóa lớp học và các lịch học liên quan
            var schedules = await _context.ClassSchedules.Where(s => s.CourseClassId == id).ToListAsync();
            if (schedules.Any())
            {
                _context.ClassSchedules.RemoveRange(schedules);
            }

            _context.CourseClasses.Remove(courseClass);
            await _context.SaveChangesAsync();

            return NoContent(); // Xóa thành công
        }

        [HttpGet("available-for-registration")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<IEnumerable<CourseClassDto>>> GetAvailableClassesForRegistration()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                return Unauthorized("User ID không hợp lệ.");
            }

            // 1. Lấy danh sách ID các lớp mà học viên đã đăng ký (đang chờ hoặc đã duyệt)
            var registeredClassIdList = await _context.CourseRegistrations
                 .Where(r => r.StudentId == studentId && (r.Status == "Approved" || r.Status == "Pending"))
                 .Select(r => r.CourseClassId)
                 .ToListAsync(); // Dùng ToListAsync() để tương thích tốt hơn
            var registeredClassIds = new HashSet<int>(registeredClassIdList);

            var now = DateTime.UtcNow;

            // 2. Lấy các lớp học thỏa mãn điều kiện:
            //    - Chưa nằm trong danh sách đã đăng ký
            //    - Còn trong thời gian cho phép đăng ký
            var availableClasses = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Coach)
                .Include(cc => cc.Registrations)
                .Where(cc => !registeredClassIds.Contains(cc.Id) &&
                               now >= cc.RegistrationStart &&
                               now <= cc.RegistrationEnd)
                .Select(cc => new CourseClassDto
                {
                    Id = cc.Id,
                    Name = cc.Name,
                    CoachId = cc.CoachId,
                    CoachName = cc.Coach.FullName,
                    CourseId = cc.CourseId,
                    CourseName = cc.Course.Name,
                    Capacity = cc.Capacity,
                    RegisteredCount = cc.Registrations.Count(r => r.Status == "Approved"), // Đếm số lượng đã duyệt
                    RegistrationStart = cc.RegistrationStart,
                    RegistrationEnd = cc.RegistrationEnd,
                    StartDate = cc.StartDate,
                    EndDate = cc.EndDate,
                    Status = cc.Status
                })
                .ToListAsync();

            return Ok(availableClasses);
        }

        private bool CourseClassExists(int id)
        {
            return _context.CourseClasses.Any(e => e.Id == id);
        }
    }
}