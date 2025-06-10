using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_BackEnd.Models; 
using System.Collections.Generic;
using System.Threading.Tasks;
using NETZONE_BackEnd.Models;

[Route("api/[controller]")]
[ApiController]
public class CourtsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CourtsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/courts - Lấy danh sách tất cả sân
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Court>>> GetCourts()
    {
        return await _context.Courts.ToListAsync();
    }

    // GET: api/courts/5 - Lấy một sân theo ID
    [HttpGet("{id}")]
    public async Task<ActionResult<Court>> GetCourt(int id)
    {
        var court = await _context.Courts.FindAsync(id);

        if (court == null)
        {
            return NotFound(); // Không tìm thấy sân
        }

        return court;
    }

    // POST: api/courts - Tạo một sân mới
    [HttpPost]
    public async Task<ActionResult<Court>> CreateCourt(Court court)
    {
        _context.Courts.Add(court);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCourt), new { id = court.Id }, court);
    }

    // PUT: api/courts/5 - Cập nhật một sân (bao gồm cả giá và trạng thái)
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCourt(int id, Court court)
    {
        if (id != court.Id)
        {
            return BadRequest();
        }

        // Đánh dấu đối tượng là đã bị thay đổi
        _context.Entry(court).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!_context.Courts.Any(e => e.Id == id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent(); // Cập nhật thành công
    }

    // DELETE: api/courts/5 - Xóa một sân
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourt(int id)
    {
        var court = await _context.Courts.FindAsync(id);
        if (court == null)
        {
            return NotFound();
        }

        _context.Courts.Remove(court);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}