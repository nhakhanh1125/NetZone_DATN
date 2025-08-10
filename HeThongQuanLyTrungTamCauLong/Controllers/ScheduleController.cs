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
        // In your SchedulesController.cs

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

            // Check for court availability (same as before)
            var isCourtBooked = await _context.CourtBookings
                .AnyAsync(cb => cb.CourtId == lessonDto.CourtId &&
                                 cb.BookingDate.Date == lessonDto.ScheduleDate.Date &&
                                 (cb.StartTime < lessonDto.EndTime && cb.EndTime > lessonDto.StartTime));

            if (isCourtBooked)
            {
                return BadRequest($"Sân '{court.Name}' đã được đặt trong khung giờ này vào ngày {lessonDto.ScheduleDate:dd/MM/yyyy}.");
            }

            // --- REFACTORED LOGIC ---

            // 1. Create CourtBooking (no changes here)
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
            await _context.SaveChangesAsync(); // Save to get the Booking ID

            // 2. Create ClassSchedule directly WITHOUT a temporary pattern
            var newSchedule = new ClassSchedule
            {
                CourseClassId = lessonDto.CourseClassId,
                ScheduleDate = lessonDto.ScheduleDate.Date,
                CoachId = courseClass.CoachId,
                CourtId = lessonDto.CourtId,
                CourtBookingId = newBooking.Id,

                // Populate the schedule's own time fields
                StartTime = lessonDto.StartTime,
                EndTime = lessonDto.EndTime,

                // Set PatternId to null since this is a single lesson
                PatternId = null
            };
            _context.ClassSchedules.Add(newSchedule);
            await _context.SaveChangesAsync();

            // You probably need a DTO here to return, but for simplicity, we return the entity.
            return Ok(newSchedule);
        }

        // POST: api/schedules/generate/{classId}
        /// <summary>
        /// Tạo các lịch học (ClassSchedule) dựa trên mẫu (Pattern) của một lớp học.
        /// </summary>
        /// <param name="classId">ID của lớp học.</param>
        /// <returns>Số lượng lịch học được tạo.</returns>
        /// 

        [HttpPost("generate/{classId}")]
        [Authorize(Roles = "Admin")] // It's good practice to restrict this to Admins
        public async Task<IActionResult> Generate(int classId, [FromQuery] int courtId)
        {
            // 1. SETUP & VALIDATION
            // ===============================================
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var currentUserId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            var courseClass = await _context.CourseClasses
                .Include(c => c.Patterns.Where(p => !p.IsSingleUse)) // Only include actual patterns
                .FirstOrDefaultAsync(c => c.Id == classId);

            if (courseClass == null)
            {
                return NotFound($"Không tìm thấy lớp học với ID={classId}.");
            }

            var court = await _context.Courts.FindAsync(courtId);
            if (court == null)
            {
                return NotFound($"Không tìm thấy sân với ID={courtId}.");
            }

            var patterns = courseClass.Patterns
                .GroupBy(p => new { p.DayOfWeek, p.StartTime, p.EndTime })
                .Select(g => g.First())
                .ToList();

            if (!patterns.Any())
            {
                return BadRequest("Lớp học này chưa có mẫu lịch học nào để tạo lịch.");
            }

            // 2. PRE-FETCH DATA FOR PERFORMANCE
            // ===============================================
            // Fetch all potential conflicts in one go to avoid N+1 query issues.
            var startDate = courseClass.StartDate.Date;
            var endDate = courseClass.EndDate.Date;

            // Get all existing bookings for the target court and date range
            var existingBookings = await _context.CourtBookings
                .Include(b => b.CourseClass) // Include class info for better error messages
                .Where(b => b.CourtId == courtId &&
                             b.BookingDate >= startDate &&
                             b.BookingDate <= endDate &&
                             b.Status != BookingStatus.Cancelled)
                .ToListAsync();

            // Get all existing schedules for this class to avoid creating duplicates
            var existingSchedules = (await _context.ClassSchedules
                .Where(cs => cs.CourseClassId == classId &&
                             cs.ScheduleDate >= startDate &&
                             cs.ScheduleDate <= endDate)
                .Select(cs => new { cs.ScheduleDate, cs.StartTime })
                .ToListAsync())
                .ToHashSet();


            // 3. GENERATE SCHEDULES (IN-MEMORY)
            // ===============================================
            var newSchedulesToCreate = new List<ClassSchedule>();
            var newBookingsToCreate = new List<CourtBooking>();

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var patternsForToday = patterns.Where(p => p.DayOfWeek == date.DayOfWeek);

                foreach (var pattern in patternsForToday)
                {
                    // CHECK 1: Skip if this exact schedule already exists for the class.
                    if (existingSchedules.Contains(new { ScheduleDate = date, pattern.StartTime }))
                    {
                        continue;
                    }

                    // CHECK 2: Check for conflicts with existing court bookings.
                    var conflict = existingBookings.FirstOrDefault(b =>
                        b.BookingDate.Date == date.Date &&
                        b.StartTime < pattern.EndTime && // Overlap condition
                        b.EndTime > pattern.StartTime);

                    if (conflict != null)
                    {
                        // There is a conflict, provide a specific error message.
                        string conflictReason = conflict.CourseClass != null
                            ? $"lớp học '{conflict.CourseClass.Name}'"
                            : "một lịch đặt lẻ";

                        return BadRequest(
                            $"Xung đột lịch trên sân '{court.Name}' vào ngày {date:dd/MM/yyyy} lúc {pattern.StartTime:hh\\:mm}. " +
                            $"Khung giờ này đã được đặt cho {conflictReason}."
                        );
                    }

                    // CHECK 3: Check for conflicts within the batch being generated now.
                    if (newBookingsToCreate.Any(b =>
                        b.BookingDate.Date == date.Date &&
                        b.StartTime < pattern.EndTime &&
                        b.EndTime > pattern.StartTime))
                    {
                        continue; // A different pattern on the same day already took this slot.
                    }

                    // All checks passed, create the new entities.
                    var newBooking = new CourtBooking
                    {
                        CourtId = courtId,
                        UserId = currentUserId, // The admin/user generating the schedule
                        CourseClassId = classId,
                        BookingDate = date,
                        StartTime = pattern.StartTime,
                        EndTime = pattern.EndTime,
                        Status = BookingStatus.Confirmed,
                        OriginalPrice = 0, // Assuming class bookings are free
                        Price = 0,
                        BookingTime = DateTime.UtcNow
                    };

                    newBookingsToCreate.Add(newBooking);

                    var newSchedule = new ClassSchedule
                    {
                        CourseClass = courseClass,
                        ScheduleDate = date,
                        CoachId = courseClass.CoachId,
                        CourtId = courtId,
                        CourtBooking = newBooking, // Link to the booking

                        // === Applying the Model Refactor ===
                        StartTime = pattern.StartTime,
                        EndTime = pattern.EndTime,
                        PatternId = pattern.Id
                    };

                    newSchedulesToCreate.Add(newSchedule);
                }
            }

            if (!newSchedulesToCreate.Any())
            {
                return Ok(new { Message = "Không có buổi học mới nào được tạo. Có thể lịch đã được tạo trước đó.", Count = 0 });
            }

            // 4. SAVE TO DATABASE
            // ===============================================
            // Use a transaction to ensure all or nothing is saved.
            using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    // Update class metadata
                    courseClass.SessionsPerWeek = patterns.Count;
                    courseClass.TimeSlot = string.Join(" / ", patterns.Select(p =>
                        $"{FormatDayOfWeek(p.DayOfWeek)} ({p.StartTime:hh\\:mm}-{p.EndTime:hh\\:mm})")
                        .OrderBy(s => s));

                    // Add the new records
                    _context.ClassSchedules.AddRange(newSchedulesToCreate);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    // Log the exception (ex)
                    return StatusCode(500, "Đã xảy ra lỗi khi lưu lịch học vào cơ sở dữ liệu.");
                }
            }

            // 5. RETURN RESULT
            // ===============================================
            return Ok(new
            {
                Message = $"Tạo lịch thành công!",
                Count = newSchedulesToCreate.Count
            });
        }

        // Helper function to format DayOfWeek nicely
        private string FormatDayOfWeek(DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Monday: return "Thứ 2";
                case DayOfWeek.Tuesday: return "Thứ 3";
                case DayOfWeek.Wednesday: return "Thứ 4";
                case DayOfWeek.Thursday: return "Thứ 5";
                case DayOfWeek.Friday: return "Thứ 6";
                case DayOfWeek.Saturday: return "Thứ 7";
                case DayOfWeek.Sunday: return "Chủ Nhật";
                default: return day.ToString();
            }
        }

        // GET: api/schedules/by-class/{classId}
        /// <summary>
        /// Lấy danh sách lịch học của một lớp học cụ thể.
        /// </summary>
        /// <param name="classId">ID của lớp học.</param>
        /// <returns>Danh sách ClassScheduleDto.</returns>
        // Trong ScheduleController.cs, phương thức GetClassSchedulesByClass
        [HttpGet("by-class/{classId}")]
        [Authorize(Roles = "Admin,Coach,Student")] // Cho phép các vai trò này xem lịch
        public async Task<ActionResult<IEnumerable<ClassScheduleDto>>> GetClassSchedulesByClass(int classId)
        {
            var schedules = await _context.ClassSchedules
                .Where(cs => cs.CourseClassId == classId)
                // .Include() các bảng cần thiết cho thông tin phụ
                .Include(cs => cs.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cs => cs.Coach)
                .Include(cs => cs.Court)
                // KHÔNG CẦN .Include(cs => cs.Pattern) nữa
                .Select(cs => new ClassScheduleDto
                {
                    Id = cs.Id,
                    CourseClassId = cs.CourseClassId,
                    CourseClassName = cs.CourseClass.Name,
                    CourseName = cs.CourseClass.Course.Name,
                    CoachId = cs.CoachId,
                    CoachName = cs.Coach.FullName,
                    CourtName = cs.Court.Name, // Thêm tên sân
                    CourtLocation = cs.Court.Location,
                    ScheduleDate = cs.ScheduleDate,

                    // === SỬA LỖI TẠI ĐÂY ===
                    // Lấy thời gian trực tiếp từ chính ClassSchedule
                    StartTime = cs.StartTime,
                    EndTime = cs.EndTime
                })
                .OrderBy(dto => dto.ScheduleDate)
                .ThenBy(dto => dto.StartTime)
                .ToListAsync();

            // Luôn trả về 200 OK. Nếu không có lịch, client sẽ nhận được một mảng rỗng [].
            // Đây là cách làm tiêu chuẩn và thân thiện với client hơn.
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