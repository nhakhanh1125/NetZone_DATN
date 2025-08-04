using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;

[Route("api/[controller]")]
[ApiController]
public class LocalsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public LocalsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/locals
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Local>>> GetLocals()
    {
        return await _context.Locals.OrderBy(l => l.local).ToListAsync();
    }

    // POST: api/locals
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Local>> PostLocal(Local local)
    {
        _context.Locals.Add(local);
        await _context.SaveChangesAsync();
        return Ok(local);
    }

    // PUT: api/locals/5
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PutLocal(int id, Local local)
    {
        if (id != local.Id)
        {
            return BadRequest();
        }

        _context.Entry(local).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!_context.Locals.Any(e => e.Id == id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
    }

    // DELETE: api/locals/5
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteLocal(int id)
    {
        var local = await _context.Locals.FindAsync(id);
        if (local == null)
        {
            return NotFound();
        }

        // Cẩn thận: Nếu có sân nào đang dùng location này, việc xóa có thể gây lỗi.
        // Cần có logic kiểm tra trước khi xóa.
        var isLocationInUse = await _context.Courts.AnyAsync(c => c.Location == local.local);
        if (isLocationInUse)
        {
            return BadRequest("Không thể xóa vị trí này vì đang có sân sử dụng.");
        }

        _context.Locals.Remove(local);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}