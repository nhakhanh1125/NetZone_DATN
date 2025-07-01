using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims; // Cần thiết để lấy User ID từ token
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data; // Đảm bảo đúng namespace của ApplicationDbContext
using NETZONE_Shared.DTOs; // Đảm bảo đúng namespace của CourseRegistrationDto
using NETZONE_Shared.Models; // Đảm bảo đúng namespace của CourseRegistration (entity), ApplicationUser, CourseClass, Course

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
        // Lấy danh sách TẤT CẢ các đăng ký lớp học
        // Endpoint này chỉ dành cho Admin để xem tổng quan
        [HttpGet]
        [Authorize(Roles = "Admin")] // PHÂN QUYỀN: Chỉ admin được xem tất cả đăng ký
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
                    IsStudentApproved = cr.Student.IsApproved // Map từ IsApproved
                })
                .ToListAsync();

            return Ok(registrations);
        }

        // GET: api/CourseRegistrations/my-registrations
        // Lấy danh sách các đăng ký lớp học CỦA HỌC VIÊN HIỆN TẠI
        // Endpoint này dành cho học viên để xem lịch sử đăng ký của mình
        [HttpGet("my-registrations")]
        [Authorize(Roles = "Student")] // Chỉ học viên đã đăng nhập mới được truy cập
        public async Task<ActionResult<IEnumerable<CourseRegistrationDto>>> GetMyCourseRegistrations()
        {
            // Lấy ID người dùng từ JWT token
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                // Nếu không lấy được ID người dùng hoặc không parse được Guid, trả về Unauthorized
                return Unauthorized("Invalid user ID in token or token missing.");
            }

            var registrations = await _context.CourseRegistrations
                .Where(cr => cr.StudentId == studentId) // Lọc theo ID học viên hiện tại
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
                    IsStudentApproved = cr.Student.IsApproved // Map từ IsApproved
                })
                .ToListAsync();

            if (!registrations.Any())
            {
                return NotFound("Bạn chưa có đăng ký lớp học nào.");
            }

            return Ok(registrations);
        }

        // GET: api/CourseRegistrations/5
        // Lấy thông tin một đăng ký cụ thể theo ID
        // Endpoint này có thể được truy cập bởi Admin hoặc chủ sở hữu đăng ký
        [HttpGet("{id}")]
        // Cân nhắc thêm [Authorize] và logic kiểm tra quyền sở hữu (ví dụ: User.FindFirst(ClaimTypes.NameIdentifier) == registration.StudentId)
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

            // Optional: Kiểm tra quyền sở hữu nếu đây là endpoint cho người dùng thông thường
            // var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            // if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var authenticatedUserId))
            // {
            //     if (User.IsInRole("Student") && registration.StudentId != authenticatedUserId)
            //     {
            //         return Forbid("Bạn không có quyền xem thông tin đăng ký của người khác.");
            //     }
            // }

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
                IsStudentApproved = registration.Student.IsApproved // Map từ IsApproved
            };

            return Ok(registrationDto);
        }

        // POST: api/CourseRegistrations
        // Đăng ký một lớp học mới
        // Endpoint này dành cho học viên để đăng ký
        [HttpPost]
        [Authorize(Roles = "Student")] // Chỉ học viên được phép đăng ký
        public async Task<IActionResult> RegisterForCourse([FromBody] CourseRegistrationDto registrationDto)
        {
            // ModelState.IsValid sẽ kiểm tra các thuộc tính [Required] trong CourseRegistrationDto
            // (Hiện tại CourseRegistrationDto chỉ có StudentId, CourseClassId, Status (string?), v.v.)
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Lấy ID người dùng từ token để đảm bảo không thể mạo danh đăng ký cho người khác
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            Guid authenticatedUserId;

            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out authenticatedUserId))
            {
                return Unauthorized("Bạn cần đăng nhập để thực hiện chức năng này.");
            }

            // Đảm bảo học viên chỉ đăng ký cho chính họ
            if (registrationDto.StudentId != authenticatedUserId)
            {
                return Forbid("Bạn không được phép đăng ký thay cho người dùng khác.");
            }

            // Lấy thông tin học viên để kiểm tra IsApproved
            var student = await _context.Users.FirstOrDefaultAsync(u => u.Id == registrationDto.StudentId);
            if (student == null)
            {
                // Lỗi này hiếm xảy ra nếu User ID từ token là hợp lệ
                return BadRequest("Học viên không tồn tại.");
            }

            // Kiểm tra trạng thái duyệt tài khoản của học viên (IsApproved)
            if (!student.IsApproved)
            {
                return Forbid("Tài khoản của bạn chưa được duyệt. Vui lòng liên hệ quản trị viên để tài khoản được kích hoạt.");
            }

            // Kiểm tra xem CourseClass có tồn tại không
            var courseClass = await _context.CourseClasses
                                            .Include(cc => cc.Course) // Cần include Course để lấy Course.Name
                                            .Include(cc => cc.Coach)  // Cần include Coach để lấy Coach.FullName
                                            .FirstOrDefaultAsync(cc => cc.Id == registrationDto.CourseClassId);
            if (courseClass == null)
            {
                return BadRequest("ID lớp học không hợp lệ. Lớp học không tồn tại.");
            }

            // Kiểm tra thời gian đăng ký của lớp học
            if (DateTime.UtcNow < courseClass.RegistrationStart || DateTime.UtcNow > courseClass.RegistrationEnd)
            {
                return BadRequest("Thời gian đăng ký cho lớp học này hiện không mở.");
            }

            // Kiểm tra sức chứa của lớp học
            var currentApprovedRegistrations = await _context.CourseRegistrations
                                                             .CountAsync(cr => cr.CourseClassId == registrationDto.CourseClassId && cr.Status == "Approved");
            if (currentApprovedRegistrations >= courseClass.Capacity)
            {
                return BadRequest("Lớp học đã đủ chỗ.");
            }

            // Kiểm tra học viên đã đăng ký lớp này chưa (đang chờ hoặc đã duyệt)
            var existingRegistration = await _context.CourseRegistrations
                                                     .AnyAsync(cr => cr.StudentId == registrationDto.StudentId &&
                                                                     cr.CourseClassId == registrationDto.CourseClassId &&
                                                                     (cr.Status == "Pending" || cr.Status == "Approved"));
            if (existingRegistration)
            {
                return Conflict("Học viên đã đăng ký hoặc có một đăng ký đang chờ xử lý cho lớp học này.");
            }

            // Tạo một CourseRegistration entity mới từ DTO nhận được
            // Backend sẽ gán các giá trị mặc định cho các trường như RegisteredAt, Status
            var newRegistration = new CourseRegistration
            {
                StudentId = registrationDto.StudentId,
                CourseClassId = registrationDto.CourseClassId,
                RegisteredAt = DateTime.UtcNow,         // Gán thời gian đăng ký ở backend
                Status = "Pending",                     // Trạng thái ban đầu luôn là "Pending"
                PaymentAmount = registrationDto.PaymentAmount, // Lấy từ DTO nếu frontend gửi lên
                PaymentDate = registrationDto.PaymentDate      // Lấy từ DTO nếu frontend gửi lên
            };

            _context.CourseRegistrations.Add(newRegistration);
            await _context.SaveChangesAsync();

            // Tạo DTO trả về với đầy đủ thông tin cần thiết
            var createdRegistrationDto = new CourseRegistrationDto
            {
                Id = newRegistration.Id,
                StudentId = newRegistration.StudentId,
                StudentFullName = student.FullName, // Sử dụng đối tượng student đã lấy
                CourseClassId = newRegistration.CourseClassId,
                CourseClassName = courseClass.Name, // Sử dụng đối tượng courseClass đã lấy
                CourseName = courseClass.Course?.Name, // Kiểm tra null cho Course
                CourseClassCoachName = courseClass.Coach?.FullName, // Kiểm tra null cho Coach
                CourseClassStartDate = courseClass.StartDate,
                CourseClassEndDate = courseClass.EndDate,
                Status = newRegistration.Status,
                RegisteredAt = newRegistration.RegisteredAt,
                PaymentAmount = newRegistration.PaymentAmount,
                PaymentDate = newRegistration.PaymentDate,
                IsStudentApproved = student.IsApproved // Map từ IsApproved
            };

            // Trả về 201 Created với DTO của đăng ký mới được tạo
            return CreatedAtAction(nameof(GetCourseRegistration), new { id = createdRegistrationDto.Id }, createdRegistrationDto);
        }


        // PUT: api/CourseRegistrations/5/status
        // Cho phép thay đổi trạng thái đăng ký (thường dành cho Admin)
        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")] // Chỉ Admin mới được thay đổi trạng thái
        public async Task<IActionResult> UpdateRegistrationStatus(int id, [FromQuery] string status)
        {
            // SỬA ĐỔI QUAN TRỌNG: Include Student để có thể cập nhật trạng thái duyệt của học viên
            var registration = await _context.CourseRegistrations
                                             .Include(cr => cr.Student) // Đảm bảo tải thông tin học viên
                                             .FirstOrDefaultAsync(cr => cr.Id == id);

            if (registration == null)
            {
                return NotFound("Không tìm thấy đăng ký lớp học.");
            }

            // Ánh xạ trạng thái từ tiếng Việt (nếu frontend dùng) sang tiếng Anh (backend)
            // hoặc xác thực trực tiếp nếu frontend gửi tiếng Anh.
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
            // else: giữ nguyên 'status' nếu nó đã là tiếng Anh hoặc không khớp


            var allowedStatuses = new[] { "Pending", "Paid", "Approved", "Cancelled" };
            if (!allowedStatuses.Contains(finalStatus, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest($"Trạng thái '{status}' không hợp lệ. Các giá trị cho phép là: {string.Join(", ", allowedStatuses)}.");
            }

            registration.Status = finalStatus;

            // Logic xử lý dựa trên thay đổi trạng thái
            if (finalStatus.Equals("Approved", StringComparison.OrdinalIgnoreCase))
            {
                // Chỉ cập nhật PaymentDate nếu chưa có và có PaymentAmount > 0
                if (!registration.PaymentDate.HasValue && registration.PaymentAmount.HasValue && registration.PaymentAmount > 0)
                {
                    registration.PaymentDate = DateTime.UtcNow;
                }

                // --- LOGIC: TỰ ĐỘNG DUYỆT TÀI KHOẢN HỌC VIÊN KHI ĐĂNG KÝ ĐƯỢC DUYỆT ---
                if (registration.Student != null && !registration.Student.IsApproved)
                {
                    registration.Student.IsApproved = true;
                    registration.Student.ApprovedAt = DateTime.UtcNow;
                    // Thay đổi trên navigation property Student sẽ được Entity Framework theo dõi
                    // và lưu khi SaveChangesAsync() của context được gọi.
                }
            }
            // Thêm các logic khác cho trạng thái "Cancelled", "Paid" nếu cần
            // Ví dụ: khi chuyển sang "Cancelled", có thể ghi nhận hoàn tiền hoặc gửi email
            // else if (finalStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)) { ... }


            try
            {
                await _context.SaveChangesAsync(); // Sẽ lưu cả thay đổi của CourseRegistration và ApplicationUser
            }
            catch (DbUpdateConcurrencyException)
            {
                // Xử lý xung đột đồng thời nếu đăng ký đã bị sửa/xóa bởi người khác
                if (!CourseRegistrationExists(id))
                {
                    return NotFound("Đăng ký đã bị xóa bởi người khác.");
                }
                else
                {
                    throw; // Ném lại ngoại lệ cho các lỗi đồng thời khác
                }
            }
            catch (Exception ex)
            {
                // Bắt các lỗi chung khác trong quá trình lưu
                return StatusCode(500, $"Đã xảy ra lỗi máy chủ khi cập nhật trạng thái: {ex.Message}");
            }

            return NoContent(); // Trả về 204 No Content khi cập nhật thành công
        }

        // GET: api/CourseRegistrations/my-registered-classes (Endpoint mới cho frontend)
        // Lấy danh sách các CourseClassDto mà một học viên đã đăng ký (dùng để lọc trên frontend)
        [HttpGet("my-registered-classes")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<IEnumerable<CourseClassDto>>> GetMyRegisteredClasses([FromQuery] Guid studentId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var currentUserId) || currentUserId != studentId)
            {
                // Đảm bảo studentId trong query string khớp với ID của người dùng hiện tại từ token
                return Forbid("Bạn không có quyền xem thông tin đăng ký của học viên khác.");
            }

            var registeredClasses = await _context.CourseRegistrations
                .Where(cr => cr.StudentId == studentId && (cr.Status == "Approved" || cr.Status == "Pending"))
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course) // Để lấy Course.Name
                .Include(cr => cr.CourseClass.Coach) // Để lấy Coach.FullName
                .Select(cr => new CourseClassDto // Map lại sang CourseClassDto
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