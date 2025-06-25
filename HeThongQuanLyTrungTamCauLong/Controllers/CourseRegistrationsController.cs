using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data; // Đảm bảo đúng namespace của DbContext
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models; // Đảm bảo đúng namespace của các Models (CourseClass, Course, ApplicationUser)

namespace NETZONE_BackEnd.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CourseRegistrationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        // Nếu bạn cần UserManager cho các thao tác khác ngoài GetMyCourseRegistrations, hãy uncomment và inject.
        // private readonly UserManager<ApplicationUser> _userManager;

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
                .Include(cr => cr.Student) // Để lấy Student.FullName
                .Include(cr => cr.CourseClass) // Để lấy CourseClass.Name, StartDate, EndDate
                    .ThenInclude(cc => cc.Course) // Từ CourseClass, include Course để lấy Course.Name
                .Include(cr => cr.CourseClass.Coach) // Từ CourseClass, include Coach để lấy Coach.FullName
                .Select(cr => new CourseRegistrationDto
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName, // Lấy tên đầy đủ của học viên
                    CourseClassId = cr.CourseClassId,
                    CourseClassName = cr.CourseClass.Name, // << THÊM DÒNG NÀY ĐỂ LẤY TÊN LỚP
                    CourseName = cr.CourseClass.Course.Name, // Lấy tên khóa học
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate,
                    CourseClassCoachName = cr.CourseClass.Coach.FullName, // << THÊM DÒNG NÀY ĐỂ LẤY TÊN HLV
                    CourseClassStartDate = cr.CourseClass.StartDate,     // << THÊM DÒNG NÀY ĐỂ LẤY NGÀY BẮT ĐẦU LỚP
                    CourseClassEndDate = cr.CourseClass.EndDate          // << THÊM DÒNG NÀY ĐỂ LẤY NGÀY KẾT THÚC LỚP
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
                .Include(cr => cr.CourseClass.Coach) // << THÊM DÒNG NÀY
                .Where(cr => cr.Id == id)
                .Select(cr => new CourseRegistrationDto
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName,
                    CourseClassId = cr.CourseClassId,
                    CourseClassName = cr.CourseClass.Name, // << THÊM DÒNG NÀY
                    CourseName = cr.CourseClass.Course.Name,
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate,
                    CourseClassCoachName = cr.CourseClass.Coach.FullName, // << THÊM DÒNG NÀY
                    CourseClassStartDate = cr.CourseClass.StartDate,     // << THÊM DÒNG NÀY
                    CourseClassEndDate = cr.CourseClass.EndDate          // << THÊM DÒNG NÀY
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
            // Lưu ý: Nếu ApplicationUser.Id là string, và StudentId là Guid, bạn cần chuyển đổi để so sánh
          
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

            // Cần truy xuất lại registration để có đầy đủ dữ liệu cho DTO
            // hoặc trả về DTO đã được populate các trường liên quan
            var createdRegistration = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc.Course)
                .Include(cr => cr.CourseClass.Coach)
                .Where(cr => cr.Id == registration.Id)
                .Select(cr => new CourseRegistrationDto
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName,
                    CourseClassId = cr.CourseClassId,
                    CourseClassName = cr.CourseClass.Name,
                    CourseName = cr.CourseClass.Course.Name,
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate,
                    CourseClassCoachName = cr.CourseClass.Coach.FullName,
                    CourseClassStartDate = cr.CourseClass.StartDate,
                    CourseClassEndDate = cr.CourseClass.EndDate
                })
                .FirstOrDefaultAsync();

            return CreatedAtAction(nameof(GetCourseRegistration), new { id = createdRegistration.Id }, createdRegistration);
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
            // CHÚ Ý: Nếu frontend của bạn chỉ gửi "Đang hoạt động" và "Đã hủy",
            // bạn cần ánh xạ chúng trở lại các giá trị mà backend hiểu ("Approved", "Cancelled").
            // Ví dụ:
            string backendStatus = status; // Mặc định là giữ nguyên
            if (status == "Đang hoạt động")
            {
                backendStatus = "Approved";
            }
            else if (status == "Đã hủy")
            {
                backendStatus = "Cancelled";
            }
            // else if (status == "Chờ duyệt") { backendStatus = "Pending"; }
            // else if (status == "Đã thanh toán") { backendStatus = "Paid"; }


            var allowedStatuses = new[] { "Pending", "Paid", "Approved", "Cancelled" };
            if (!allowedStatuses.Contains(backendStatus, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest($"Trạng thái không hợp lệ. Các giá trị cho phép là: {string.Join(", ", allowedStatuses)}.");
            }

            registration.Status = backendStatus; // Gán trạng thái đã được ánh xạ

            // Logic xử lý dựa trên thay đổi trạng thái
            if (backendStatus.Equals("Approved", StringComparison.OrdinalIgnoreCase))
            {
                // Chỉ cập nhật PaymentDate nếu chưa có và có PaymentAmount > 0
                if (!registration.PaymentDate.HasValue && registration.PaymentAmount.HasValue && registration.PaymentAmount > 0)
                {
                    registration.PaymentDate = DateTime.UtcNow;
                }
            }
            // else if (backendStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)) { ... }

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

        // GET: api/CourseRegistrations/my-registrations
        [Authorize] // Chỉ những người đã đăng nhập mới xem được đăng ký của mình
        [HttpGet("my-registrations")]
        public async Task<IActionResult> GetMyCourseRegistrations()
        {
            // Lấy ID người dùng từ JWT token
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var studentId))
            {
                return Unauthorized("Invalid user ID in token.");
            }

            var registrations = await _context.CourseRegistrations
                .Where(cr => cr.StudentId == studentId) // Lọc theo ID học viên
                .Include(cr => cr.Student) // Để lấy Student.FullName
                .Include(cr => cr.CourseClass) // Để lấy CourseClass.Name, StartDate, EndDate
                    .ThenInclude(cc => cc.Course) // Từ CourseClass, include Course để lấy Course.Name
                .Include(cr => cr.CourseClass.Coach) // Từ CourseClass, include Coach để lấy Coach.FullName
                .Select(cr => new CourseRegistrationDto // Sử dụng lại hoặc tạo DTO mới phù hợp hơn
                {
                    Id = cr.Id,
                    StudentId = cr.StudentId,
                    StudentFullName = cr.Student.FullName,
                    CourseClassId = cr.CourseClassId,
                    CourseClassName = cr.CourseClass.Name, // Thêm tên lớp học
                    CourseName = cr.CourseClass.Course.Name,
                    CourseClassCoachName = cr.CourseClass.Coach.FullName, // Thêm tên HLV
                    Status = cr.Status,
                    RegisteredAt = cr.RegisteredAt,
                    PaymentAmount = cr.PaymentAmount,
                    PaymentDate = cr.PaymentDate,
                    CourseClassStartDate = cr.CourseClass.StartDate, // Thêm thông tin thời gian lớp học
                    CourseClassEndDate = cr.CourseClass.EndDate
                })
                .ToListAsync();

            if (!registrations.Any())
            {
                return NotFound("Không tìm thấy đăng ký lớp học nào cho học viên này.");
            }

            return Ok(registrations);
        }
    }
}