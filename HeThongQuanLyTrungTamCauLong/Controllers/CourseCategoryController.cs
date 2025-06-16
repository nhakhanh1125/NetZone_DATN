// Controllers/CourseCategoriesController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_BackEnd.DTO;

using NETZONE_BackEnd.Models;

[ApiController]
[Route("api/[controller]")]
public class CourseCategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public CourseCategoriesController(ApplicationDbContext db) => _db = db;

    // GET: api/coursecategories
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseCategoryDto>>> GetAll()
    {
        var list = await _db.CourseCategory
            .Select(c => new CourseCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description
            })
            .ToListAsync();
        return Ok(list);
    }

    // GET: api/coursecategories/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseCategoryDto>> GetById(int id)
    {
        var cat = await _db.CourseCategory
            .Where(c => c.Id == id)
            .Select(c => new CourseCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description
            })
            .FirstOrDefaultAsync();

        if (cat == null) return NotFound();
        return Ok(cat);
    }

    // POST: api/coursecategories
    [HttpPost]
    public async Task<ActionResult<CourseCategoryDto>> Create([FromBody] CreateCourseCategoryDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var entity = new CourseCategory
        {
            Name = dto.Name,
            Description = dto.Description
        };

        _db.CourseCategory.Add(entity);
        await _db.SaveChangesAsync();

        var result = new CourseCategoryDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description
        };
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // PUT: api/coursecategories/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCourseCategoryDto dto)
    {
        if (id != dto.Id)
            return BadRequest("ID không khớp.");

        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var entity = await _db.CourseCategory.FindAsync(id);
        if (entity == null) return NotFound();

        entity.Name = dto.Name;
        entity.Description = dto.Description;

        _db.CourseCategory.Update(entity);
        await _db.SaveChangesAsync();
        return Ok();
    }

    // DELETE: api/coursecategories/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.CourseCategory.FindAsync(id);
        if (entity == null) return NotFound();

        // Kiểm tra xem đã có Course nào đang dùng category này chưa
        bool used = await _db.Courses.AnyAsync(c => c.CategoryId == id);
        if (used)
            return BadRequest(new { message = "Không thể xóa: có khóa học đang thuộc danh mục này." });

        _db.CourseCategory.Remove(entity);
        await _db.SaveChangesAsync();
        return Ok();
    }
}
