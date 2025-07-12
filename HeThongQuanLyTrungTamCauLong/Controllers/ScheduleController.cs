using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims; // Cần thiết để lấy User ID từ token
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data; // Đảm bảo đúng namespace của ApplicationDbContext
using NETZONE_Shared.DTOs; // Đảm bảo đúng namespace của ClassScheduleDto
using NETZONE_Shared.Models; // Đảm bảo đúng namespace của ClassSchedule, CourseClass, Course, ApplicationUser, Pattern, Attendance, CourseRegistration

namespace NETZONE_BackEnd.Controllers
{
    [ApiController]
    [Route("api/schedules")] // Route chung cho các API về lịch trình
    public class ScheduleController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ScheduleController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: api/schedules/generate/{classId}
        /// <summary>
        /// Tạo các lịch học (ClassSchedule) dựa trên mẫu (Pattern) của một lớp học.
        /// </summary>
        /// <param name="classId">ID của lớp học.</param>
        /// <returns>Số lượng lịch học được tạo.</returns>
        [HttpPost("generate/{classId}")]
        public async Task<IActionResult> Generate(int classId, [FromQuery] int courtId)
        {
            var cls = await _context.CourseClasses
                                    .Include(c => c.Patterns)
                                    .FirstOrDefaultAsync(c => c.Id == classId);
            if (cls == null) return NotFound();

            var court = await _context.Courts.FindAsync(courtId);
            if (court == null) return NotFound();

            // Tính 1 lần: loại bỏ các pattern trùng hệt nhau
            var distinctPatterns = cls.Patterns
                .GroupBy(p => new { p.DayOfWeek, p.StartTime, p.EndTime })
                .Select(g => g.First())
                .ToList();

            var schedules = new List<ClassSchedule>();
            var current = cls.StartDate.Date;
            var end = cls.EndDate.Date;

            while (current <= end)
            {
                // Chỉ lặp qua các pattern đã distinct cho ngày đó
                var todays = distinctPatterns
                    .Where(p => p.DayOfWeek == current.DayOfWeek);

                foreach (var pat in todays)
                {
                    bool conflictDb = await _context.CourtBookings.AnyAsync(b =>
                        b.CourtId == courtId &&
                        b.BookingDate >= current &&
                        b.BookingDate < current.AddDays(1) &&
                        b.StartTime < pat.EndTime &&
                        b.EndTime > pat.StartTime &&
                        b.Status != BookingStatus.Cancelled);

                    bool conflictBatch = schedules.Any(s =>
                        s.CourtId == courtId &&
                        s.ScheduleDate == current &&
                        s.CourtBooking.StartTime < pat.EndTime &&
                        s.CourtBooking.EndTime > pat.StartTime);

                    if (conflictDb || conflictBatch)
                        return BadRequest($"Conflict on {current:yyyy-MM-dd} " +
                                          $"{pat.StartTime:hh\\:mm}–{pat.EndTime:hh\\:mm}");

                    var booking = new CourtBooking
                    {
                        CourtId = courtId,
                        UserId = cls.CoachId,
                        BookingDate = current,
                        StartTime = pat.StartTime,
                        EndTime = pat.EndTime,
                        Status = BookingStatus.Confirmed,
                        Price = 0
                    };
                    _context.CourtBookings.Add(booking);

                    schedules.Add(new ClassSchedule
                    {
                        CourseClassId = classId,
                        ScheduleDate = current,
                        PatternId = pat.Id,
                        CoachId = cls.CoachId,
                        CourtId = courtId,
                        CourtBooking = booking
                    });
                }

                current = current.AddDays(1);
            }

            _context.ClassSchedules.AddRange(schedules);
            await _context.SaveChangesAsync();
            return Ok(new { count = schedules.Count });
        }




        // GET: api/schedules/by-class/{classId}
        /// <summary>
        /// Lấy danh sách lịch học của một lớp học cụ thể.
        /// </summary>
        /// <param name="classId">ID của lớp học.</param>
        /// <returns>Danh sách ClassScheduleDto.</returns>
        // Trong ScheduleController.cs, phương thức GetClassSchedulesByClass
        [HttpGet("by-class/{classId}")]
        [Authorize(Roles = "Admin,Coach,Student")] // Cho phép Admin, Coach, Student xem
        public async Task<ActionResult<IEnumerable<ClassScheduleDto>>> GetClassSchedulesByClass(int classId)
        {
            var schedules = await _context.ClassSchedules
                  .Where(cs => cs.CourseClassId == classId)
                  .Include(cs => cs.CourseClass)
                      .ThenInclude(cc => cc.Course)
                  .Include(cs => cs.Coach) // Cần include Coach để lấy FullName
                  .Include(cs => cs.Court)
                  .Include(cs => cs.Pattern) // Cần Pattern để lấy StartTime, EndTime
                  .Select(cs => new ClassScheduleDto
                  {
                      Id = cs.Id,
                      CourseClassId = cs.CourseClassId,
                      CourseClassName = cs.CourseClass.Name,
                      CourseName = cs.CourseClass.Course != null ? cs.CourseClass.Course.Name : "N/A",
                      CoachId = cs.CoachId,
                      CoachName = cs.Coach != null ? cs.Coach.FullName : "N/A",
                      CourtLocation = cs.Court != null ? cs.Court.Location : "N/A",
                      ScheduleDate = cs.ScheduleDate,

                      // StartTime và EndTime đã được ánh xạ vào ClassScheduleDto
                      StartTime = cs.Pattern.StartTime,
                      EndTime = cs.Pattern.EndTime,

                      //Location = cs.Location // Ánh xạ Location nếu có trong ClassSchedule entity
                  })
                  .OrderBy(cs => cs.ScheduleDate)
                  // SỬA DÒNG NÀY: Sắp xếp theo thuộc tính StartTime CỦA ClassScheduleDto
                  .ThenBy(cs => cs.StartTime) // <-- CHÍNH XÁC LÀ cs.StartTime (của DTO)
                  .ToListAsync();

            if (!schedules.Any())
            {
                return NotFound("Không tìm thấy lịch học nào cho lớp này.");
            }

            return Ok(schedules);
        }


        // GET: api/schedules/for-attendance/{scheduleId}
        /// <summary>
        /// Lấy danh sách học viên và trạng thái điểm danh cho một buổi học cụ thể.
        /// </summary>
        /// <param name="scheduleId">ID của buổi học.</param>
        /// <returns>Danh sách học viên và trạng thái điểm danh.</returns>
        [HttpGet("for-attendance/{scheduleId}")]
        [Authorize(Roles = "Admin,Coach")] // Chỉ Admin hoặc Coach mới được điểm danh
        public async Task<IActionResult> GetForAttendance(int scheduleId)
        {
            var sched = await _context.ClassSchedules
                .Include(s => s.CourseClass)
                    .ThenInclude(cc => cc.Registrations.Where(cr => cr.Status == "Approved")) // Chỉ lấy đăng ký đã duyệt
                        .ThenInclude(r => r.Student)
                .Include(s => s.Attendances)
                .FirstOrDefaultAsync(s => s.Id == scheduleId);

            if (sched == null) return NotFound("Không tìm thấy buổi học.");

            // Ánh xạ sang một DTO ẩn danh cho mục đích này.
            var attendanceDto = sched.CourseClass.Registrations
                .Select(r => new
                {
                    ScheduleId = scheduleId,
                    StudentId = r.StudentId,
                    FullName = r.Student.FullName,
                    IsPresent = sched.Attendances
                                    .FirstOrDefault(a => a.ClassScheduleId == sched.Id && a.StudentId == r.StudentId) // Kiểm tra ClassScheduleId và StudentId
                                    ?.IsPresent ?? false
                })
                .ToList(); // ToList() để thực thi truy vấn

            if (!attendanceDto.Any())
            {
                // Có thể không có học viên nào được duyệt cho lớp này
                return Ok(new List<object>());
            }

            return Ok(attendanceDto);
        }

        // GET: api/schedules/my-schedules
        /// <summary>
        /// Lấy lịch học của học viên hiện tại dựa trên các đăng ký lớp học đã được duyệt.
        /// </summary>
        /// <returns>Danh sách ClassScheduleDto.</returns>
        [HttpGet("my-schedules")]
        [Authorize(Roles = "Student")] // Chỉ học viên mới được lấy lịch học của mình
        public async Task<ActionResult<IEnumerable<ClassScheduleDto>>> GetMySchedules()
        {
            // Lấy ID người dùng từ JWT token (được cung cấp tự động bởi [Authorize])
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                return Unauthorized("ID người dùng không hợp lệ trong token hoặc token bị thiếu.");
            }

            // Lấy tất cả các ClassSchedule cho các CourseClass mà học viên đã đăng ký và đăng ký đó được "Approved"
            var mySchedules = await _context.ClassSchedules
                .Include(cs => cs.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cs => cs.Coach) // Include Coach để lấy FullName
                .Include(cs => cs.Pattern) // Cần Pattern để lấy StartTime, EndTime
                .Include(cs => cs.Attendances)
                .Where(cs => cs.CourseClass.Registrations.Any(cr =>
                    cr.StudentId == studentId &&
                    cr.Status == "Approved")) // CHỈ LẤY LỊCH HỌC TỪ CÁC ĐĂNG KÝ ĐÃ ĐƯỢC DUYỆT
                .Select(cs => new ClassScheduleDto
                {
                    Id = cs.Id,
                    CourseClassId = cs.CourseClassId,
                    CourseClassName = cs.CourseClass.Name,
                    CourseName = cs.CourseClass.Course != null ? cs.CourseClass.Course.Name : "N/A", // Xử lý null
                    CoachId = cs.CoachId,
                    CoachName = cs.Coach != null ? cs.Coach.FullName : "N/A", // Xử lý null
                    ScheduleDate = cs.ScheduleDate,
                    StartTime = cs.Pattern.StartTime, // Lấy từ Pattern
                    EndTime = cs.Pattern.EndTime,     // Lấy từ Pattern
                    CourtName = cs.Court.Name,             // << LẤY TÊN SÂN >>
                    CourtLocation = cs.Court.Location,
                    //Location = cs.Location,            // Ánh xạ Location nếu có trong ClassSchedule entity
                    CurrentUserIsPresent = cs.Attendances  // logic để lấy trạng thái điểm danh của học viên hiện tại
                                             .Where(a => a.StudentId == studentId)
                                             .Select(a => (bool?)a.IsPresent)
                                             .FirstOrDefault(),
                    // << LẤY NHẬN XÉT CỦA BUỔI HỌC >>
                    LessonComment = _context.LessonComments
                                .Where(lc => lc.ClassScheduleId == cs.Id)
                                .Select(lc => lc.Content)
                                .FirstOrDefault()
                })
                .OrderBy(cs => cs.ScheduleDate) // Sắp xếp theo ngày để dễ xem
                .ThenBy(cs => cs.StartTime)      // Sắp xếp theo thời gian bắt đầu
                .ToListAsync();

            if (!mySchedules.Any())
            {
                return NotFound("Không tìm thấy lịch học nào cho bạn (có thể chưa đăng ký hoặc đăng ký chưa được duyệt).");
            }

            return Ok(mySchedules);
        }

        [HttpDelete("{scheduleId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteSchedule(int scheduleId)
        {
            // Tìm buổi học cần xóa, bao gồm cả booking liên quan
            var schedule = await _context.ClassSchedules
                .Include(s => s.CourtBooking)
                .FirstOrDefaultAsync(s => s.Id == scheduleId);

            if (schedule == null)
            {
                return NotFound("Không tìm thấy buổi học.");
            }

            // Xóa booking liên quan trước để tránh lỗi khóa ngoại
            if (schedule.CourtBooking != null)
            {
                _context.CourtBookings.Remove(schedule.CourtBooking);
            }

            // Xóa bản thân buổi học
            _context.ClassSchedules.Remove(schedule);

            await _context.SaveChangesAsync();

            return NoContent(); // Trả về 204 No Content khi thành công
        }
    }
}