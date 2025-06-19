using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
// using Microsoft.AspNetCore.Authorization; // Không cần nếu không phân quyền
// using Microsoft.AspNetCore.Identity; // Không cần nếu không kiểm tra người dùng hiện tại

namespace NETZONE_BackEnd.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CourseRegistrationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        // private readonly UserManager<ApplicationUser> _userManager; // Không cần nếu không kiểm tra người dùng hiện tại

        public CourseRegistrationsController(ApplicationDbContext context /*, UserManager<ApplicationUser> userManager*/)
        {
            _context = context;
            // _userManager = userManager;
        }

        // GET: api/CourseRegistrations
        // Lấy danh sách tất cả các đăng ký lớp học
        [HttpGet]
        public async Task<IActionResult> GetCourseRegistrations()
        {
            var registrations = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Select(cr => new CourseRegistrationDto
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName,
                    CourseClassId = cr.CourseClassId,
                    CourseName = cr.CourseClass.Course.Name,
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate
                })
                .ToListAsync();

            return Ok(registrations);
        }

        // GET: api/CourseRegistrations/5
        // Lấy thông tin một đăng ký cụ thể theo ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetCourseRegistration(int id)
        {
            var registration = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Where(cr => cr.Id == id)
                .Select(cr => new CourseRegistrationDto
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName,
                    CourseClassId = cr.CourseClassId,
                    CourseName = cr.CourseClass.Course.Name,
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate
                })
                .FirstOrDefaultAsync();

            if (registration == null)
            {
                return NotFound("Không tìm thấy đăng ký lớp học.");
            }

            return Ok(registration);
        }


        // POST: api/CourseRegistrations
        // Cho phép bất kỳ ai đăng ký lớp học - Không cần phân quyền
        [HttpPost]
        public async Task<IActionResult> RegisterForCourse([FromBody] CourseRegistration registration)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // --- Đã bỏ qua kiểm tra người dùng hiện tại ---
            // Bạn vẫn nên đảm bảo StudentId tồn tại trong DB
            var studentExists = await _context.Users.AnyAsync(u => u.Id == registration.StudentId);
            if (!studentExists)
            {
                return BadRequest("ID học viên không hợp lệ hoặc học viên không tồn tại.");
            }
            // --- Kết thúc bỏ qua ---

            // Kiểm tra xem CourseClass có tồn tại không
            var courseClass = await _context.CourseClasses
                                            .FirstOrDefaultAsync(cc => cc.Id == registration.CourseClassId);
            if (courseClass == null)
            {
                return BadRequest("ID lớp học không hợp lệ. Lớp học không tồn tại.");
            }

            // Kiểm tra xem thời gian đăng ký có mở không
            if (DateTime.UtcNow < courseClass.RegistrationStart || DateTime.UtcNow > courseClass.RegistrationEnd)
            {
                return BadRequest("Thời gian đăng ký cho lớp học này hiện không mở.");
            }

            // Kiểm tra sức chứa lớp học
            var currentApprovedRegistrations = await _context.CourseRegistrations
                                                            .CountAsync(cr => cr.CourseClassId == registration.CourseClassId && cr.Status == "Approved");
            if (currentApprovedRegistrations >= courseClass.Capacity)
            {
                return BadRequest("Lớp học đã đủ chỗ.");
            }

            // Kiểm tra xem học viên đã đăng ký lớp này chưa (đang chờ xử lý hoặc đã được duyệt)
            var existingRegistration = await _context.CourseRegistrations
                                                    .AnyAsync(cr => cr.StudentId == registration.StudentId &&
                                                                    cr.CourseClassId == registration.CourseClassId &&
                                                                    (cr.Status == "Pending" || cr.Status == "Approved"));
            if (existingRegistration)
            {
                return Conflict("Học viên đã đăng ký hoặc có một đăng ký đang chờ xử lý cho lớp học này.");
            }

            registration.RegisteredAt = DateTime.UtcNow;
            registration.Status = "Pending"; // Trạng thái ban đầu là đang chờ duyệt/thanh toán

            _context.CourseRegistrations.Add(registration);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCourseRegistration), new { id = registration.Id }, registration);
        }


        // PUT: api/CourseRegistrations/5/status
        // Cho phép thay đổi trạng thái đăng ký - Không cần phân quyền
        // Trạng thái có thể là "Pending", "Paid", "Approved", "Cancelled"
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateRegistrationStatus(int id, [FromQuery] string status)
        {
            var registration = await _context.CourseRegistrations.FindAsync(id);
            if (registration == null)
            {
                return NotFound("Không tìm thấy đăng ký lớp học.");
            }

            // Xác thực chuỗi trạng thái được cung cấp so với các giá trị cho phép
            var allowedStatuses = new[] { "Pending", "Paid", "Approved", "Cancelled" };
            if (!allowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest($"Trạng thái không hợp lệ. Các giá trị cho phép là: {string.Join(", ", allowedStatuses)}.");
            }

            registration.Status = status;

            // Logic xử lý dựa trên thay đổi trạng thái
            if (status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
            {
                if (!registration.PaymentDate.HasValue && registration.PaymentAmount.HasValue && registration.PaymentAmount > 0)
                {
                    registration.PaymentDate = DateTime.UtcNow;
                }
            }
            // else if (status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)) { ... }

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

            return NoContent();
        }

        private bool CourseRegistrationExists(int id)
        {
            return _context.CourseRegistrations.Any(e => e.Id == id);
        }
    }
}