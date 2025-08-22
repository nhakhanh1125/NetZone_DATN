using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System.Security.Claims;
using System.Text.RegularExpressions;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    public CoursesController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }
 [HttpGet("all")]
    public async Task<ActionResult<IEnumerable<CourseDto>>> GetCourses(
       [FromQuery] CourseQueryParameters q)
    {
        var query = _db.Courses
            .Include(c => c.Category)
            .Include(c => c.CourseReviews)
            .AsQueryable();
        query = query.Where(c => c.isActive);
        // Lọc theo danh mục
        if (q.CategoryId.HasValue)
            query = query.Where(c => c.CategoryId == q.CategoryId);

        // Lọc theo level
        if (!string.IsNullOrEmpty(q.Level))
            query = query.Where(c => c.Level == q.Level);

        // Lọc theo trạng thái mở đăng ký
        if (q.IsRegistrationOpen.HasValue && q.IsRegistrationOpen.Value)
        {
            var now = DateTime.UtcNow;
            query = query.Where(c => c.Classes.Any(cl =>
                cl.RegistrationStart <= now && cl.RegistrationEnd >= now));
        }

        // Lọc theo rating tối thiểu
        if (q.MinRating.HasValue)
            query = query.Where(c =>
                c.CourseReviews.Any() &&
                c.CourseReviews.Average(r => r.Rating) >= q.MinRating.Value);

        // Tìm kiếm theo tên
        if (!string.IsNullOrEmpty(q.SearchTerm))
            query = query.Where(c =>
                c.Name.Contains(q.SearchTerm));

        // Lấy dữ liệu và ánh xạ sang DTO
        var result = await query
            .Select(c => new CourseDto1
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                Level = c.Level,
                ImageUrl = c.ImageUrl,
                CategoryId = c.CategoryId,
                CategoryName = c.Category.Name,
                AverageRating = c.CourseReviews.Any()
                    ? c.CourseReviews.Average(r => r.Rating)
                    : 0,
                IsRegistrationOpen = c.Classes.Any(cl =>
                    cl.RegistrationStart <= DateTime.UtcNow
                    && cl.RegistrationEnd >= DateTime.UtcNow)
            })
            .ToListAsync();

        return Ok(result);
    }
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
                Level = c.Level,
                ImageUrl = c.ImageUrl
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseDto>> GetById(int id)
    {
        var c = await _db.Courses
            .Where(x => x.Id == id )
            .Select(c => new CourseDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                DurationMonths = c.DurationMonths,
                CategoryId = c.CategoryId,
                IsActive = c.isActive,
                Level = c.Level,
                ImageUrl = c.ImageUrl
            })
            .FirstOrDefaultAsync();

        if (c == null) return NotFound();
        return Ok(c);
    }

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
            Level = dto.Level,
            ImageUrl = dto.ImageUrl // Đường dẫn ảnh (nếu có)
        };

        _db.Courses.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(new CourseDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            Price = entity.Price,
            DurationMonths = entity.DurationMonths,
            CategoryId = entity.CategoryId,
            IsActive = entity.isActive,
            Level = entity.Level,
            ImageUrl = entity.ImageUrl
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCourseDto dto)
    {
        if (id != dto.Id) return BadRequest("ID không khớp.");
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var entity = await _db.Courses.FindAsync(id);
        if (entity == null) return NotFound();

        entity.Name = dto.Name;
        entity.Description = dto.Description;
        entity.Price = dto.Price;
        entity.DurationMonths = dto.DurationMonths;
        entity.CategoryId = dto.CategoryId;
        entity.isActive = dto.IsActive;
        entity.Level = dto.Level;
        entity.ImageUrl = dto.ImageUrl;

        _db.Courses.Update(entity);
        await _db.SaveChangesAsync();

        return Ok();
    }
    // Trong file Controllers/CoursesController.cs

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        var course = await _db.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound();
        }

        // KIỂM TRA ĐIỀU KIỆN: Chỉ xóa nếu khóa học chưa có lớp nào
        var hasClasses = await _db.CourseClasses.AnyAsync(c => c.CourseId == id);
        if (hasClasses)
        {
            // Trả về lỗi nếu đã có lớp học
            return BadRequest("Không thể xóa khóa học này vì đã có lớp học được tạo. Vui lòng xóa các lớp học liên quan trước.");
        }

        // Nếu không có lớp, tiến hành xóa
        _db.Courses.Remove(course);
        await _db.SaveChangesAsync();

        return NoContent(); // Thành công
    }
    // POST: api/courses/upload-image
         // POST: api/courses/upload-image
    [HttpPost("upload-image")]
    [RequestSizeLimit(10_000_000)]
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("Ảnh không hợp lệ.");

        // Thư mục wwwroot/uploads/courses
        var uploadsDir = Path.Combine(_env.WebRootPath!, "uploads", "courses");
        Directory.CreateDirectory(uploadsDir);

        // Lấy tên gốc, chỉ giữ tối đa 10 ký tự, bỏ khoảng trắng và ký tự đặc biệt
        var original = Path.GetFileNameWithoutExtension(file.FileName);
        var cleaned = Regex.Replace(original, @"[^\w\-]", "");
        if (cleaned.Length > 10) cleaned = cleaned.Substring(0, 10);

        // Suffix bằng timestamp ổn định, cũng ngắn gọn
        var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{cleaned}_{timestamp}{ext}";

        var savePath = Path.Combine(uploadsDir, fileName);

        try
        {
            using var stream = new FileStream(savePath, FileMode.Create);
            await file.CopyToAsync(stream);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Lỗi khi lưu ảnh: {ex.Message}");
        }

        // Trả về đường dẫn public
        var url = $"{Request.Scheme}://{Request.Host}/uploads/courses/{fileName}";
        return Ok(new { ImageUrl = url });
    }
    // === GET PUBLIC COURSES ===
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
                CategoryName = c.Category.Name,
                ImageUrl = c.ImageUrl
            }).ToListAsync();
        return Ok(courses);
    }



    // GET: api/courses/public/{id:int}
    [HttpGet("public/{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CourseDetailsDto>> GetPublicCourseDetails(int id)
    {
        // Lấy userId nếu đã đăng nhập
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Guid.TryParse(userIdString, out var userId);

        var courseDetails = await _db.Courses
            .Where(c => c.Id == id && c.isActive)
            .Include(c => c.Category)
            .Include(c => c.Classes!)
                .ThenInclude(cc => cc.Coach)
            .Include(c => c.Classes!)
                .ThenInclude(cc => cc.Registrations)
            .Include(c => c.CourseReviews)
            .Select(c => new CourseDetailsDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                Level = c.Level,
                CategoryName = c.Category.Name,
                ImageUrl = c.ImageUrl,
                AverageRating = c.CourseReviews.Any()
                    ? Math.Round(c.CourseReviews.Average(r => r.Rating), 1)
                    : 0.0,
                Classes = c.Classes!
               // === THAY ĐỔI Ở ĐÂY ===
               // Lọc các lớp thỏa mãn điều kiện:
               // 1. SessionsPerWeek > 0 (Có buổi học mỗi tuần)
               // 2. TimeSlot không rỗng (Đã có lịch học cụ thể)
               .Where(cc => cc.SessionsPerWeek > 0
                             && !string.IsNullOrEmpty(cc.TimeSlot)
                             && cc.Status != "Cancelled")
                    .Select(cc => new PublicCourseClassDto
                    {
                        Id = cc.Id,
                        Name = cc.Name,
                        CoachName = cc.Coach.FullName!,
                        CoachAvatarUrl = cc.Coach.AvatarUrl,
                        RegistrationStart = cc.RegistrationStart,
                        RegistrationEnd = cc.RegistrationEnd,
                        SessionsPerWeek = cc.SessionsPerWeek,
                        TimeSlot = cc.TimeSlot,
                        Capacity = cc.Capacity,
                        RegisteredCount = cc.Registrations!.Count(r => r.Status == "Paid" || r.Status == "Pending")
                    })
                    .OrderBy(cc => cc.RegistrationStart)
                    .ToList(),

                //LOGIC KIỂM TRA
                IsRegisteredByCurrentUser = (userId != Guid.Empty)
                    && c.Classes.Any(cl => cl.Registrations.Any(r =>
                        r.StudentId == userId &&
                        (r.Status == "Pending" || r.Status == "Paid" || r.Status == "Approved")))
            })
            .FirstOrDefaultAsync();

        return Ok(courseDetails);
    }

    [HttpGet("my-courses")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<MyCourseDto>>> GetMyRegisteredCourses()
    {
        var studentIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(studentIdString, out var studentId))
        {
            return Unauthorized("User ID không hợp lệ.");
        }

        var registeredCourses = await _db.CourseRegistrations
            .Where(cr => cr.StudentId == studentId)
            .Include(cr => cr.CourseClass.Course)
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

        return Ok(new { message = "Gửi đánh giá thành công!" });
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<CourseReviewAdminDto>>> GetReviewsForAdmin([FromQuery] string? searchTerm)
    {
        var query = _db.CourseReviews
            .Include(r => r.Student)
            .Include(r => r.Course)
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

    [HttpGet("{courseId:int}/reviews")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<CourseReviewAdminDto>>> GetReviewsForCourse(int courseId)
    {
        var courseExists = await _db.Courses.AnyAsync(c => c.Id == courseId && c.isActive);
        if (!courseExists)
            return NotFound("Không tìm thấy khóa học.");

        var reviews = await _db.CourseReviews
            .Where(r => r.CourseId == courseId)
            .Include(r => r.Student)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new CourseReviewAdminDto
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                StudentName = r.Student.FullName ?? "Anonymous",
                CourseName = ""
            })
            .ToListAsync();

        return Ok(reviews);
    }
    
}
    