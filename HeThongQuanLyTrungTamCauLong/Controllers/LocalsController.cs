using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
public class LocalsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public LocalsController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
    {
        _context = context;
        _webHostEnvironment = webHostEnvironment;
    }

    // === ENDPOINTS CHO NGƯỜI DÙNG (PUBLIC) ===

    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<LocalDto>>> GetPublicLocals()
    {
        var locals = await _context.Locals
            .Where(l => l.IsActive == true) // Chỉ lấy các khu vực đang hoạt động
            .Select(l => new LocalDto
            {
                Id = l.Id,
                Name = l.Name,
                Description = l.Description,
                IsActive = l.IsActive ?? false
            })
            .OrderBy(l => l.Name)
            .ToListAsync();
        return Ok(locals);
    }

    [HttpGet("public/{localName}")]
    [AllowAnonymous]
    public async Task<ActionResult<LocalDetailsDto>> GetPublicLocalDetails(string localName)
    {
        var local = await _context.Locals
            .Include(l => l.Images)
            .Where(l => l.IsActive == true && l.Name.ToLower() == localName.ToLower()) // Chỉ lấy nếu đang hoạt động
            .Select(l => new LocalDetailsDto
            {
                Id = l.Id,
                Name = l.Name,
                Description = l.Description,
                Images = l.Images!.Select(img => new LocalImageDto
                {
                    Id = img.Id,
                    ImageUrl = img.ImageUrl,
                    Caption = img.Caption
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (local == null)
        {
            return NotFound($"Không tìm thấy khu vực '{localName}' hoặc khu vực này đang tạm ngưng hoạt động.");
        }

        return Ok(local);
    }

    // === ENDPOINTS CHO QUẢN TRỊ VIÊN (ADMIN) ===

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<LocalDto>>> GetLocals()
    {
        var locals = await _context.Locals
            .Select(l => new LocalDto
            {
                Id = l.Id,
                Name = l.Name,
                Description = l.Description,
                IsActive = l.IsActive ?? false
            })
            .OrderBy(l => l.Name)
            .ToListAsync();
        return Ok(locals);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<LocalDto>> GetLocal(int id)
    {
        var local = await _context.Locals
            .Include(l => l.Images)
            .Where(l => l.Id == id)
            .Select(l => new LocalDto
            {
                Id = l.Id,
                Name = l.Name,
                Description = l.Description,
                IsActive = l.IsActive ?? false,
                Images = l.Images!.Select(img => new LocalImageDto
                {
                    Id = img.Id,
                    ImageUrl = img.ImageUrl,
                    Caption = img.Caption
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (local == null)
        {
            return NotFound();
        }

        return Ok(local);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<LocalDto>> PostLocal([FromBody] LocalCreateUpdateDto dto)
    {
        if (await _context.Locals.AnyAsync(l => l.Name.ToLower() == dto.Name.ToLower()))
        {
            return BadRequest($"Tên vị trí '{dto.Name}' đã tồn tại.");
        }

        var newLocal = new Local
        {
            Name = dto.Name,
            Description = dto.Description,
            IsActive = dto.IsActive
        };

        _context.Locals.Add(newLocal);
        await _context.SaveChangesAsync();

        var resultDto = new LocalDto { Id = newLocal.Id, Name = newLocal.Name, Description = newLocal.Description, IsActive = newLocal.IsActive ?? false };
        return CreatedAtAction(nameof(GetLocal), new { id = newLocal.Id }, resultDto);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PutLocal(int id, [FromBody] LocalUpdateDto dto)
    {
        if (id != dto.Id)
        {
            return BadRequest("ID không khớp.");
        }

        if (await _context.Locals.AnyAsync(l => l.Name.ToLower() == dto.NewName.ToLower() && l.Id != id))
        {
            return BadRequest($"Tên vị trí '{dto.NewName}' đã tồn tại.");
        }

        var localToUpdate = await _context.Locals.FindAsync(id);
        if (localToUpdate == null)
        {
            return NotFound();
        }

        if (dto.OldName != dto.NewName)
        {
            var courtsToUpdate = await _context.Courts
                .Where(c => c.Location == dto.OldName)
                .ToListAsync();

            foreach (var court in courtsToUpdate)
            {
                court.Location = dto.NewName;
            }
        }

        localToUpdate.Name = dto.NewName;
        localToUpdate.Description = dto.Description;
        localToUpdate.IsActive = dto.IsActive; // Cập nhật cả trạng thái

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id}/toggle-status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ToggleLocalStatus(int id)
    {
        var local = await _context.Locals.FindAsync(id);
        if (local == null)
        {
            return NotFound();
        }
        local.IsActive = !(local.IsActive ?? false);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteLocal(int id)
    {
        var local = await _context.Locals.FindAsync(id);
        if (local == null)
        {
            return NotFound();
        }

        // Kiểm tra an toàn: Không cho xóa nếu vẫn còn sân thuộc khu vực này
        var hasCourts = await _context.Courts.AnyAsync(c => c.Location == local.Name);
        if (hasCourts)
        {
            return BadRequest("Không thể xóa vị trí này vì vẫn còn sân đang được liên kết. Vui lòng xóa hoặc di chuyển các sân trước.");
        }

        _context.Locals.Remove(local);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id}/images")]
    [Authorize(Roles = "Admin")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<LocalImageDto>> UploadLocalImage(int id, IFormFile file)
    {
        if (file == null || file.Length == 0) return BadRequest("No file uploaded.");
        var local = await _context.Locals.FindAsync(id);
        if (local == null) return NotFound("Local not found.");

        var uploadsFolderPath = Path.Combine(_webHostEnvironment.WebRootPath, "images", "locals");
        if (!Directory.Exists(uploadsFolderPath))
        {
            Directory.CreateDirectory(uploadsFolderPath);
        }

        var uniqueFileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(uploadsFolderPath, uniqueFileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var localImage = new LocalImage
        {
            ImageUrl = $"/images/locals/{uniqueFileName}",
            Caption = file.FileName,
            LocalId = id
        };

        _context.LocalImages.Add(localImage);
        await _context.SaveChangesAsync();

        var imageDto = new LocalImageDto
        {
            Id = localImage.Id,
            ImageUrl = localImage.ImageUrl,
            Caption = localImage.Caption
        };

        return Ok(imageDto);
    }
}
