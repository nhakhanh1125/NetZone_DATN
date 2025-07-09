// Controllers/CoursesController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;

using NETZONE_Shared.Models;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public CoursesController(ApplicationDbContext db) => _db = db;

    // GET: api/courses
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseDto>>> GetAll([FromQuery] bool onlyActive = true)
    {
        var query = _db.Courses.AsQueryable();
        if (onlyActive)
            query = query.Where(c => c.isActive);

        var list = await query
            .Select(c => new CourseDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                DurationMonths = c.DurationMonths,
                CategoryId = c.CategoryId,
                IsActive = c.isActive,
                Level = c.Level
            })
            .ToListAsync();

        return Ok(list);
    }

    // GET: api/courses/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseDto>> GetById(int id)
    {
        var c = await _db.Courses
            .Where(x => x.Id == id && x.isActive)
            .Select(c => new CourseDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                DurationMonths = c.DurationMonths,
                CategoryId = c.CategoryId,
                IsActive = c.isActive,
                Level = c.Level
            })
            .FirstOrDefaultAsync();

        if (c == null) return NotFound();
        return Ok(c);
    }

    // POST: api/courses
    [HttpPost]
    public async Task<ActionResult<CourseDto>> Create([FromBody] CreateCourseDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var entity = new Course
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            DurationMonths = dto.DurationMonths,
            CategoryId = dto.CategoryId,
            isActive = dto.IsActive,
            Level = dto.Level
        };

        _db.Courses.Add(entity);
        await _db.SaveChangesAsync();

        var result = new CourseDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            Price = entity.Price,
            DurationMonths = entity.DurationMonths,
            CategoryId = entity.CategoryId,
            IsActive = entity.isActive,
            Level = entity.Level
        };

        return Ok();
    }

    // PUT: api/courses/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCourseDto dto)
    {
        if (id != dto.Id)
            return BadRequest("ID không khớp.");

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var entity = await _db.Courses.FindAsync(id);
        if (entity == null)
            return NotFound();

        // Map từng trường
        entity.Name = dto.Name;
        entity.Description = dto.Description;
        entity.Price = dto.Price;
        entity.DurationMonths = dto.DurationMonths;
        entity.CategoryId = dto.CategoryId;
        entity.isActive = dto.IsActive;
        entity.Level = dto.Level;

        _db.Courses.Update(entity);
        await _db.SaveChangesAsync();
        return Ok();
    }

    // DELETE: api/courses/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var course = await _db.Courses.FindAsync(id);
        if (course == null)
            return NotFound();

        // Check FK
        bool hasClasses = await _db.CourseClasses.AnyAsync(cc => cc.CourseId == id);
        if (hasClasses)
            return BadRequest(new { message = "Không thể xóa: đã có lớp liên quan." });

        // Soft-delete
        course.isActive = false;
        _db.Courses.Update(course);
        await _db.SaveChangesAsync();
        return Ok();
    }

    // GET: api/courses/public - Lấy danh sách khóa học công khai
    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<CourseListDto>>> GetPublicCourses()
    {
        var courses = await _db.Courses
            .Where(c => c.isActive)
            .Include(c => c.Category)
            .Select(c => new CourseListDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                Level = c.Level,
                CategoryName = c.Category.Name
            }).ToListAsync();
        return Ok(courses);
    }

    // GET: api/courses/public/{id} - Lấy chi tiết khóa học công khai
    [HttpGet("public/{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CourseDetailsDto>> GetPublicCourseDetails(int id)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid.TryParse(userIdString, out var userId);

        var courseDetails = await _db.Courses
            .Where(c => c.Id == id && c.isActive)
            .Include(c => c.Category)
            .Include(c => c.Classes!)
                .ThenInclude(cc => cc.Coach)
            .Include(c => c.Classes!)
                .ThenInclude(cc => cc.Registrations)
            .Select(c => new CourseDetailsDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                Level = c.Level,
                CategoryName = c.Category.Name,
                Classes = c.Classes!.Select(cc => new PublicCourseClassDto 
                {
                    Id = cc.Id,
                    Name = cc.Name,
                    CoachName = cc.Coach.FullName,
                    Capacity = cc.Capacity,
                    RegisteredCount = cc.Registrations!.Count()
                }).ToList(),
                IsRegisteredByCurrentUser = (userId != Guid.Empty) &&
                                            c.Classes.Any(cl => cl.Registrations.Any(r => r.StudentId == userId))
            }).FirstOrDefaultAsync();

        if (courseDetails == null) return NotFound();
        return Ok(courseDetails);
    }

    // POST: api/courses/register-class - Học viên đăng ký vào một lớp
    [HttpPost("register-class")]
    [Authorize]
    public async Task<IActionResult> RegisterForClass([FromBody] int classId)
    {
        var studentIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(studentIdString, out var studentId))
        {
            return Unauthorized("User ID không hợp lệ.");
        }

        var courseClass = await _db.CourseClasses.Include(cc => cc.Registrations).FirstOrDefaultAsync(cc => cc.Id == classId);
        if (courseClass == null) return NotFound("Không tìm thấy lớp học.");

        if (courseClass.Registrations!.Count >= courseClass.Capacity) return BadRequest("Lớp đã đủ sỉ số.");

        var alreadyRegistered = await _db.CourseRegistrations.AnyAsync(r => r.StudentId == studentId && r.CourseClass.CourseId == courseClass.CourseId);
        if (alreadyRegistered) return BadRequest("Bạn đã đăng ký khóa học này rồi.");

        var registration = new CourseRegistration
        {
            StudentId = studentId,
            CourseClassId = classId,
            RegisteredAt = DateTime.UtcNow,
            Status = "Approved"
        };

        _db.CourseRegistrations.Add(registration);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Đăng ký lớp học thành công!" });
    }

    // GET: api/courses/my-courses - Lấy các khóa học đã đăng ký của user
    [HttpGet("my-courses")]
    [Authorize] // Yêu cầu phải đăng nhập
    public async Task<ActionResult<IEnumerable<MyCourseDto>>> GetMyRegisteredCourses()
    {
        var studentIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(studentIdString, out var studentId))
        {
            return Unauthorized("User ID không hợp lệ.");
        }

        var registeredCourses = await _db.CourseRegistrations
            .Where(cr => cr.StudentId == studentId)
            .Include(cr => cr.CourseClass.Course) // Nối bảng để lấy tên khóa học
            .Select(cr => new MyCourseDto
            {
                CourseId = cr.CourseClass.Course.Id,
                CourseName = cr.CourseClass.Course.Name,
                ClassName = cr.CourseClass.Name,
                RegistrationDate = cr.RegisteredAt,
                RegistrationStatus = cr.Status
            })
            .OrderByDescending(c => c.RegistrationDate)
            .ToListAsync();

        return Ok(registeredCourses);
    }

    // === API ĐỂ HỌC VIÊN GỬI ĐÁNH GIÁ ===
    // POST: api/coursereviews/PostReview
    [HttpPost("PostReview")]
    [Authorize]
    public async Task<IActionResult> PostReview([FromBody] CourseReviewCreateDto createDto)
    {
        var studentIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(studentIdString, out var studentId))
        {
            return Unauthorized();
        }

        var isRegistered = await _db.CourseRegistrations
            .AnyAsync(cr => cr.StudentId == studentId && cr.CourseClass.CourseId == createDto.CourseId);

        if (!isRegistered)
        {
            return Forbid("Bạn chỉ có thể đánh giá khóa học mà bạn đã tham gia.");
        }

        var review = new CourseReview
        {
            StudentId = studentId,
            CourseId = createDto.CourseId,
            Rating = createDto.Rating,
            Comment = createDto.Comment,
            CreatedAt = DateTime.UtcNow
        };

        _db.CourseReviews.Add(review);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Gửi đánh giá thành công! Cảm ơn bạn." });
    }

    // === API CHO ADMIN XEM ĐÁNH GIÁ ===
    // GET: api/coursereviews/admin
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<CourseReviewAdminDto>>> GetReviewsForAdmin([FromQuery] string? searchTerm)
    {
        var query = _db.CourseReviews
            .Include(r => r.Student)  // Nối bảng để lấy tên học viên
            .Include(r => r.Course)   // Nối bảng để lấy tên khóa học
            .AsQueryable();

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(r =>
                r.Comment.Contains(searchTerm) ||
                r.Student.FullName!.Contains(searchTerm) ||
                r.Course.Name.Contains(searchTerm));
        }

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new CourseReviewAdminDto
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                StudentName = r.Student.FullName,
                CourseName = r.Course.Name
            })
            .ToListAsync();

        return Ok(reviews);
    }

    // GET: api/courses/{courseId}/reviews - Lấy tất cả đánh giá của một khóa học
    [HttpGet("{courseId:int}/reviews")]
    [AllowAnonymous] // Cho phép truy cập công khai
    public async Task<ActionResult<IEnumerable<CourseReviewAdminDto>>> GetReviewsForCourse(int courseId)
    {
        // Kiểm tra xem khóa học có tồn tại và đang hoạt động không
        var courseExists = await _db.Courses.AnyAsync(c => c.Id == courseId && c.isActive);
        if (!courseExists)
        {
            return NotFound("Không tìm thấy khóa học.");
        }

        var reviews = await _db.CourseReviews
            .Where(r => r.CourseId == courseId)
            .Include(r => r.Student) // Nối bảng để lấy tên học viên
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new CourseReviewAdminDto // Có thể dùng lại DTO của Admin vì nó có đủ thông tin cần thiết
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                StudentName = r.Student.FullName ?? "Anonymous", // Hiển thị tên hoặc "Anonymous"
                CourseName = "" // Không cần thiết ở đây
            })
            .ToListAsync();

        return Ok(reviews);
    }
}
