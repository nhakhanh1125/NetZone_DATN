using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data; // Đảm bảo đúng namespace của ApplicationDbContext
using NETZONE_Shared.DTOs; // Đảm bảo đúng namespace của ClassScheduleDto
using NETZONE_Shared.Models; // Đảm bảo đúng namespace của ClassSchedule, CourseClass, Course, ApplicationUser, Pattern, Attendance, CourseRegistration
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims; // Cần thiết để lấy User ID từ token
using System.Threading.Tasks;

namespace NETZONE_BackEnd.Controllers
{

    [ApiController]
    [Route("api/schedules")] // Route chung cho các API về lịch trình
    public class ScheduleController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ScheduleController(ApplicationDbContext context,
                                   UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpPost("add-single")]
        [Authorize(Roles = "Admin, Coach")]
        public async Task<IActionResult> AddSingleLesson([FromBody] AddSingleLessonDto lessonDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (lessonDto.EndTime <= lessonDto.StartTime)
            {
                return BadRequest("Giờ kết thúc phải sau giờ bắt đầu.");
            }

            var courseClass = await _context.CourseClasses.FindAsync(lessonDto.CourseClassId);
            if (courseClass == null) return NotFound("Không tìm thấy lớp học.");

            var court = await _context.Courts.FindAsync(lessonDto.CourtId);
            if (court == null) return NotFound("Không tìm thấy sân.");

            // Kiểm tra sân có bị trùng lịch không
            var isCourtBooked = await _context.CourtBookings
                .AnyAsync(cb => cb.CourtId == lessonDto.CourtId &&
                                cb.BookingDate.Date == lessonDto.ScheduleDate.Date &&
                                (cb.StartTime < lessonDto.EndTime && cb.EndTime > lessonDto.StartTime));

            if (isCourtBooked)
            {
                return BadRequest($"Sân '{court.Name}' đã được đặt trong khung giờ này vào ngày {lessonDto.ScheduleDate:dd/MM/yyyy}.");
            }

            // TẠO MỘT MẪU TẠM THỜI (PATTERN) CHO TIẾT HỌC LẺ NÀY
            var singleUsePattern = new RecurrencePattern
            {
                CourseClassId = lessonDto.CourseClassId,
                DayOfWeek = lessonDto.ScheduleDate.DayOfWeek,
                StartTime = lessonDto.StartTime,
                EndTime = lessonDto.EndTime,
                IsSingleUse = true // Thêm một cờ để nhận biết và có thể ẩn đi ở UI quản lý mẫu
            };
            _context.RecurrencePatterns.Add(singleUsePattern);
            await _context.SaveChangesAsync(); // Lưu để lấy được Pattern ID

            // Tạo CourtBooking
            var newBooking = new CourtBooking
            {
                CourtId = lessonDto.CourtId,
                UserId = courseClass.CoachId,
                CourseClassId = lessonDto.CourseClassId,
                BookingDate = lessonDto.ScheduleDate.Date,
                StartTime = lessonDto.StartTime,
                EndTime = lessonDto.EndTime,
                Price = 0,
                Status = BookingStatus.Confirmed,
                BookingTime = DateTime.UtcNow
            };
            _context.CourtBookings.Add(newBooking);
            await _context.SaveChangesAsync(); // Lưu để lấy được Booking ID

            // Tạo ClassSchedule
            var newSchedule = new ClassSchedule
            {
                CourseClassId = lessonDto.CourseClassId,
                ScheduleDate = lessonDto.ScheduleDate.Date,
                PatternId = singleUsePattern.Id, // Sử dụng ID của mẫu vừa tạo
                CoachId = courseClass.CoachId,
                CourtId = lessonDto.CourtId,
                CourtBookingId = newBooking.Id
            };
            _context.ClassSchedules.Add(newSchedule);
            await _context.SaveChangesAsync();

            return Ok(newSchedule); // Trả về kết quả thành công
        }

        // POST: api/schedules/generate/{classId}
        /// <summary>
        /// Tạo các lịch học (ClassSchedule) dựa trên mẫu (Pattern) của một lớp học.
        /// </summary>
        /// <param name="classId">ID của lớp học.</param>
        /// <returns>Số lượng lịch học được tạo.</returns>
        /// 
        [HttpPost("generate/{classId}")]
        [Authorize]
        public async Task<IActionResult> Generate(int classId, [FromQuery] int courtId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var CRuserIdClaim))
            {
                return Unauthorized("ID người dùng không hợp lệ trong token hoặc token bị thiếu.");
            }

            // 1. Load class + patterns
            var cls = await _context.CourseClasses
                                    .Include(c => c.Patterns)
                                    .FirstOrDefaultAsync(c => c.Id == classId);
            if (cls == null)
                return NotFound($"Không tìm thấy lớp ID={classId}");

            // 2. Ensure court exists
            var court = await _context.Courts.FindAsync(courtId);
            if (court == null)
                return NotFound($"Không tìm thấy sân ID={courtId}");

            // 3. Build distinct patterns & update metadata
            var distinctPatterns = cls.Patterns
                .GroupBy(p => new { p.DayOfWeek, p.StartTime, p.EndTime })
                .Select(g => g.First())
                .ToList();

            cls.TimeSlot = string.Join("; ",
                distinctPatterns
                .GroupBy(p => new { p.StartTime, p.EndTime })
                .Select(g =>
                {
                    var days = g.Select(p =>
                        p.DayOfWeek == DayOfWeek.Sunday
                            ? "Chủ nhật"
                            : $"Thứ {(int)p.DayOfWeek + 1}")
                    .OrderBy(s => s == "Chủ nhật" ? 8 : int.Parse(s.Split(' ')[1]))
                    .ToArray();

                    return $"{string.Join(", ", days)} - {g.Key.StartTime:hh\\:mm}-{g.Key.EndTime:hh\\:mm}";
                }));
            cls.SessionsPerWeek = distinctPatterns.Count;

            // 4. Generate schedules
            var schedules = new List<ClassSchedule>();
            var startDate = cls.StartDate.Date;
            var endDate = cls.EndDate.Date;

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var todays = distinctPatterns
                    .Where(p => p.DayOfWeek == date.DayOfWeek);

                foreach (var pat in todays)
                {
                    // a) Fetch overlapping bookings
                    var dbConflicts = await _context.CourtBookings
                        .Include(b => b.CourseClass)
                        .Where(b =>
                            b.CourtId == courtId &&
                            b.BookingDate == date &&
                            b.StartTime < pat.EndTime &&
                            b.EndTime > pat.StartTime &&
                            b.Status != BookingStatus.Cancelled)
                        .ToListAsync();

                    // b) If any from another class → abort
                    var crossClass = dbConflicts
                        .FirstOrDefault(b =>
                            b.CourseClassId.HasValue &&
                            b.CourseClassId.Value != classId);
                    if (crossClass != null)
                    {
                        var otherName = crossClass.CourseClass?.Name
                                        ?? $"ID={crossClass.CourseClassId}";
                        return BadRequest(
                            $"Xung đột với lớp “{otherName}” " +
                            $"ngày {date:dd/MM/yyyy} " +
                            $"{pat.StartTime:hh\\:mm}-{pat.EndTime:hh\\:mm}");
                    }

                    // c) For the rest, check **who** made the booking
                    foreach (var b in dbConflicts)
                    {
                        var bookingUser = await _userManager.FindByIdAsync(b.UserId.ToString());
                        bool isAdminBooking = bookingUser != null
                                              && await _userManager.IsInRoleAsync(bookingUser, "Admin");

                        if (!isAdminBooking)
                        {
                            // non-admin booking → always abort
                            return BadRequest(
                                $"Conflict with existing booking on {date:yyyy-MM-dd} " +
                                $"{pat.StartTime:hh\\:mm}-{pat.EndTime:hh\\:mm}");
                        }
                        // otherwise (admin‐made) we silently ignore
                    }

                    // d) Batch conflict → skip
                    if (schedules.Any(s =>
                        s.CourtId == courtId &&
                        s.ScheduleDate == date &&
                        s.CourtBooking.StartTime < pat.EndTime &&
                        s.CourtBooking.EndTime > pat.StartTime))
                    {
                        continue;
                    }
                    // 4a. Skip if this slot already exists in the DB
                    bool alreadyExists = await _context.ClassSchedules
                        .AnyAsync(cs =>
                            cs.CourseClassId == classId &&
                            cs.ScheduleDate == date &&
                            cs.PatternId == pat.Id);
                    if (alreadyExists)
                        continue;
                    // e) Create booking + schedule **by the currentUserId**
                    var booking = new CourtBooking
                    {
                        CourtId = courtId,
                        UserId = CRuserIdClaim,
                        CourseClassId = classId,
                        BookingDate = date,
                        StartTime = pat.StartTime,
                        EndTime = pat.EndTime,
                        Status = BookingStatus.Confirmed,
                        OriginalPrice = 0,
                        Price = 0
                    };
                    _context.CourtBookings.Add(booking);

                    schedules.Add(new ClassSchedule
                    {
                        CourseClassId = classId,
                        ScheduleDate = date,
                        PatternId = pat.Id,
                        CoachId = cls.CoachId,
                        CourtId = courtId,
                        CourtBooking = booking
                    });
                }
            }

            // 5. Save all changes
            _context.ClassSchedules.AddRange(schedules);
            await _context.SaveChangesAsync();

            // 6. Return the number created
            return Ok(new { Count = schedules.Count });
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
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<IEnumerable<ClassScheduleDto>>> GetMySchedules()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                return Unauthorized("ID người dùng không hợp lệ trong token hoặc token bị thiếu.");
            }

            var mySchedules = await _context.ClassSchedules
                .Include(cs => cs.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cs => cs.Coach)
                .Include(cs => cs.Pattern)
                .Include(cs => cs.Court) // << ĐẢM BẢO BẠN CÓ INCLUDE COURT >>
                .Include(cs => cs.Attendances)
                .Where(cs => cs.CourseClass.Registrations.Any(cr =>
                    cr.StudentId == studentId &&
                    cr.Status == "Approved"))
                .Select(cs => new ClassScheduleDto
                {
                    Id = cs.Id,
                    CourseClassId = cs.CourseClassId,
                    CourseClassName = cs.CourseClass.Name,
                    CourseName = cs.CourseClass.Course != null ? cs.CourseClass.Course.Name : "N/A",

                    // --- DÒNG CẦN THÊM ĐÂY ---
                    // Lấy CourseId trực tiếp từ CourseClass (vì có quan hệ khóa ngoại)
                    CourseId = cs.CourseClass.CourseId,

                    CoachId = cs.CoachId,
                    CoachName = cs.Coach != null ? cs.Coach.FullName : "N/A",
                    ScheduleDate = cs.ScheduleDate,
                    StartTime = cs.Pattern.StartTime,
                    EndTime = cs.Pattern.EndTime,
                    CourtName = cs.Court.Name,
                    CourtLocation = cs.Court.Location,
                    CurrentUserIsPresent = cs.Attendances
                                            .Where(a => a.StudentId == studentId)
                                            .Select(a => (bool?)a.IsPresent)
                                            .FirstOrDefault(),
                    LessonComment = _context.LessonComments
                                          .Where(lc => lc.ClassScheduleId == cs.Id)
                                          .Select(lc => lc.Content)
                                          .FirstOrDefault()
                })
                .OrderBy(cs => cs.ScheduleDate)
                .ThenBy(cs => cs.StartTime)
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