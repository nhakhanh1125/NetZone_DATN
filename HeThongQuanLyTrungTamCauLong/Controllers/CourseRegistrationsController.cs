using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace NETZONE_BackEnd.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CourseRegistrationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CourseRegistrationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/CourseRegistrations
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<CourseRegistrationDto>>> GetCourseRegistrations()
        {
            var registrations = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cr => cr.CourseClass.Coach)
                .Select(cr => new CourseRegistrationDto
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName,
                    CourseClassId = cr.CourseClassId,
                    CourseClassName = cr.CourseClass.Name,
                    CourseName = cr.CourseClass.Course.Name,
                    CourseClassCoachName = cr.CourseClass.Coach.FullName,
                    CourseClassStartDate = cr.CourseClass.StartDate,
                    CourseClassEndDate = cr.CourseClass.EndDate,
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate,
                    IsStudentApproved = cr.Student.IsApproved
                })
                .ToListAsync();

            return Ok(registrations);
        }

        // GET: api/CourseRegistrations/my-registrations
        [HttpGet("my-registrations")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<IEnumerable<CourseRegistrationDto>>> GetMyCourseRegistrations()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                return Unauthorized("Invalid user ID in token or token missing.");
            }

            var registrations = await _context.CourseRegistrations
                .Where(cr => cr.StudentId == studentId)
                .Include(cr => cr.Student)
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cr => cr.CourseClass.Coach)
                .Select(cr => new CourseRegistrationDto
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName,
                    CourseClassId = cr.CourseClassId,
                    CourseClassName = cr.CourseClass.Name,
                    CourseName = cr.CourseClass.Course.Name,
                    CourseClassCoachName = cr.CourseClass.Coach.FullName,
                    CourseClassStartDate = cr.CourseClass.StartDate,
                    CourseClassEndDate = cr.CourseClass.EndDate,
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate,
                    IsStudentApproved = cr.Student.IsApproved
                })
                .ToListAsync();

            if (!registrations.Any())
            {
                return NotFound("Bạn chưa có đăng ký lớp học nào.");
            }

            return Ok(registrations);
        }

        // GET: api/CourseRegistrations/5
        [HttpGet("{id}")]
        public async Task<ActionResult<CourseRegistrationDto>> GetCourseRegistration(int id)
        {
            var registration = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cr => cr.CourseClass.Coach)
                .FirstOrDefaultAsync(cr => cr.Id == id);

            if (registration == null)
            {
                return NotFound("Không tìm thấy đăng ký lớp học.");
            }

            var registrationDto = new CourseRegistrationDto
            {
                Id = registration.Id,
                StudentId = registration.StudentId,
                StudentFullName = registration.Student.FullName,
                CourseClassId = registration.CourseClassId,
                CourseClassName = registration.CourseClass.Name,
                CourseName = registration.CourseClass.Course.Name,
                CourseClassCoachName = registration.CourseClass.Coach.FullName,
                CourseClassStartDate = registration.CourseClass.StartDate,
                CourseClassEndDate = registration.CourseClass.EndDate,
                Status = registration.Status,
                RegisteredAt = registration.RegisteredAt,
                PaymentAmount = registration.PaymentAmount,
                PaymentDate = registration.PaymentDate,
                IsStudentApproved = registration.Student.IsApproved
            };

            return Ok(registrationDto);
        }

        // POST: api/CourseRegistrations
        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> RegisterForCourse([FromBody] CourseRegistrationDto registrationDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            Guid authenticatedUserId;

            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out authenticatedUserId))
            {
                return Unauthorized("Bạn cần đăng nhập để thực hiện chức năng này.");
            }

            if (registrationDto.StudentId != authenticatedUserId)
            {
                return Forbid("Bạn không được phép đăng ký thay cho người dùng khác.");
            }

            var student = await _context.Users.FirstOrDefaultAsync(u => u.Id == registrationDto.StudentId);
            if (student == null)
            {
                return BadRequest("Học viên không tồn tại.");
            }

            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Coach)
                .FirstOrDefaultAsync(cc => cc.Id == registrationDto.CourseClassId);
            if (courseClass == null)
            {
                return BadRequest("ID lớp học không hợp lệ. Lớp học không tồn tại.");
            }

            if (DateTime.UtcNow < courseClass.RegistrationStart || DateTime.UtcNow > courseClass.RegistrationEnd)
            {
                return BadRequest("Thời gian đăng ký cho lớp học này hiện không mở.");
            }

            // Sửa logic kiểm tra số lượng đăng ký đã duyệt
            var currentPaidRegistrations = await _context.CourseRegistrations
                .CountAsync(cr => cr.CourseClassId == registrationDto.CourseClassId && cr.Status == "Paid");

            if (currentPaidRegistrations >= courseClass.Capacity)
            {
                return BadRequest("Lớp học đã đủ chỗ.");
            }

            // Sửa logic kiểm tra đăng ký trùng lặp
            var existingRegistration = await _context.CourseRegistrations
                .AnyAsync(cr => cr.StudentId == registrationDto.StudentId &&
                                cr.CourseClassId == registrationDto.CourseClassId &&
                                (cr.Status == "Pending" || cr.Status == "Paid"));
            if (existingRegistration)
            {
                return Conflict("Học viên đã đăng ký hoặc có một đăng ký đang chờ xử lý cho lớp học này.");
            }   

            // Khi tạo đăng ký mới, giữ trạng thái là "Pending" (chờ thanh toán)
            var newRegistration = new CourseRegistration
            {
                StudentId = registrationDto.StudentId,
                CourseClassId = registrationDto.CourseClassId,
                RegisteredAt = DateTime.UtcNow,
                Status = "Pending"
            };

            _context.CourseRegistrations.Add(newRegistration);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Đăng ký đã được tạo. Vui lòng thanh toán để hoàn tất.", registrationId = newRegistration.Id });
        }


        // PUT: api/CourseRegistrations/5/status
        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateRegistrationStatus(int id, [FromQuery] string status)
        {
            var registration = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .FirstOrDefaultAsync(cr => cr.Id == id);

            if (registration == null)
            {
                return NotFound("Không tìm thấy đăng ký lớp học.");
            }

            string finalStatus = status;
            if (status.Equals("Đang hoạt động", StringComparison.OrdinalIgnoreCase))
            {
                finalStatus = "Approved";
            }
            else if (status.Equals("Đã hủy", StringComparison.OrdinalIgnoreCase))
            {
                finalStatus = "Cancelled";
            }
            else if (status.Equals("Chờ duyệt", StringComparison.OrdinalIgnoreCase))
            {
                finalStatus = "Pending";
            }
            else if (status.Equals("Đã thanh toán", StringComparison.OrdinalIgnoreCase))
            {
                finalStatus = "Paid";
            }

            var allowedStatuses = new[] { "Pending", "Paid", "Approved", "Cancelled" };
            if (!allowedStatuses.Contains(finalStatus, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest($"Trạng thái '{status}' không hợp lệ. Các giá trị cho phép là: {string.Join(", ", allowedStatuses)}.");
            }

            registration.Status = finalStatus;

            if (finalStatus.Equals("Approved", StringComparison.OrdinalIgnoreCase))
            {
                if (!registration.PaymentDate.HasValue && registration.PaymentAmount.HasValue && registration.PaymentAmount > 0)
                {
                    registration.PaymentDate = DateTime.UtcNow;
                }
                if (registration.Student != null && !registration.Student.IsApproved)
                {
                    registration.Student.IsApproved = true;
                    registration.Student.ApprovedAt = DateTime.UtcNow;
                }
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseRegistrationExists(id))
                {
                    return NotFound("Đăng ký đã bị xóa bởi người khác.");
                }
                else
                {
                    throw;
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Đã xảy ra lỗi máy chủ khi cập nhật trạng thái: {ex.Message}");
            }

            return NoContent();
        }

        // GET: api/CourseRegistrations/my-registered-classes (Endpoint mới cho frontend)
        [HttpGet("my-registered-classes")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<IEnumerable<CourseClassDto>>> GetMyRegisteredClasses([FromQuery] Guid studentId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var currentUserId) || currentUserId != studentId)
            {
                return Forbid("Bạn không có quyền xem thông tin đăng ký của học viên khác.");
            }

            var registeredClasses = await _context.CourseRegistrations
                .Where(cr => cr.StudentId == studentId && (cr.Status == "Approved" || cr.Status == "Pending"))
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cr => cr.CourseClass.Coach)
                .Select(cr => new CourseClassDto
                {
                    Id = cr.CourseClass.Id,
                    Name = cr.CourseClass.Name,
                    CourseId = cr.CourseClass.CourseId,
                    CourseName = cr.CourseClass.Course.Name,
                    CoachId = cr.CourseClass.CoachId,
                    CoachName = cr.CourseClass.Coach.FullName,
                    Capacity = cr.CourseClass.Capacity,
                    RegistrationStart = cr.CourseClass.RegistrationStart,
                    RegistrationEnd = cr.CourseClass.RegistrationEnd,
                    StartDate = cr.CourseClass.StartDate,
                    EndDate = cr.CourseClass.EndDate,
                    Status = cr.CourseClass.Status
                })
                .ToListAsync();

            return Ok(registeredClasses);
        }

        // Helper method để kiểm tra sự tồn tại của CourseRegistration
        private bool CourseRegistrationExists(int id)
        {
            return _context.CourseRegistrations.Any(e => e.Id == id);
        }
    }
}

