// Controllers/CoursesController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_BackEnd.DTO;

using NETZONE_BackEnd.Models;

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
}
