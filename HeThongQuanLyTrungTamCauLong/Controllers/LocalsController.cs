using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;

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
    // GET: api/Locals/NetZone

    [HttpGet("{localName}")]
    public async Task<ActionResult<LocalDetailsDto>> GetLocalDetails(string localName)
    {
        // Tìm Local theo tên, và nạp các ảnh liên quan bằng .Include()
        var local = await _context.Locals
            .Include(l => l.Images)
        .FirstOrDefaultAsync(l => l.Name.ToLower() == localName.ToLower());

        if (local == null)
        {
            return NotFound($"Không tìm thấy khu vực với tên '{localName}'.");
        }

        // Map từ Entity sang DTO
        var localDetailsDto = new LocalDetailsDto
        {
            Id = local.Id,
            Name = local.Name,
            Description = local.Description,
            Images = local.Images.Select(img => new LocalImageDto
            {
                Id = img.Id,
                ImageUrl = img.ImageUrl,
                Caption = img.Caption
            }).ToList()
        };

        return Ok(localDetailsDto);
    }
    // GET: api/locals
    // ĐÃ SỬA: Trả về danh sách LocalDto
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LocalDto>>> GetLocals()
    {
        var locals = await _context.Locals
            .Select(l => new LocalDto
            {
                Id = l.Id,
                Name = l.Name,
                Description = l.Description
    
            })
            .OrderBy(l => l.Name)
            .ToListAsync();

        return Ok(locals);
    }

    // GET: api/locals/5
    // ĐÃ SỬA: Trả về một LocalDto
    [HttpGet("{id:int}")]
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
                Images = l.Images.Select(img => new LocalImageDto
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
    public async Task<ActionResult<LocalDto>> PostLocal([FromBody] LocalCreateUpdateDto dto)
    {
        // Kiểm tra tên đã tồn tại chưa (không phân biệt hoa thường)
        if (await _context.Locals.AnyAsync(l => l.Name.ToLower() == dto.Name.ToLower()))
        {
            return BadRequest($"Tên vị trí '{dto.Name}' đã tồn tại.");
        }

        var newLocal = new Local
        {
            Name = dto.Name,
            Description = dto.Description
        };

        _context.Locals.Add(newLocal);
        await _context.SaveChangesAsync();

        var localDto = new LocalDto { /* ... mapping ... */ }; // Ánh xạ sang DTO để trả về
        return CreatedAtAction(nameof(GetLocal), new { id = newLocal.Id }, localDto);
    }

    // PUT: api/locals/5
    // ĐÃ SỬA HOÀN TOÀN: Dùng DTO mới, kiểm tra trùng lặp và cập nhật các sân liên quan
    [HttpPut("{id}")]
    public async Task<IActionResult> PutLocal(int id, [FromBody] LocalUpdateDto dto)
    {
        if (id != dto.Id)
        {
            return BadRequest("ID không khớp.");
        }

        // Kiểm tra nếu tên mới trùng với một Local khác (trừ chính nó)
        if (await _context.Locals.AnyAsync(l => l.Name.ToLower() == dto.NewName.ToLower() && l.Id != id))
        {
            return BadRequest($"Tên vị trí '{dto.NewName}' đã tồn tại.");
        }

        var localToUpdate = await _context.Locals.FindAsync(id);
        if (localToUpdate == null)
        {
            return NotFound();
        }

        // Cập nhật các sân có vị trí là tên cũ sang tên mới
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

        // Cập nhật thông tin của Local
        localToUpdate.Name = dto.NewName;
        localToUpdate.Description = dto.Description;

        await _context.SaveChangesAsync(); // Lưu tất cả thay đổi trong một giao dịch
        return NoContent();
    }


    // DELETE: api/locals/5 - Giữ nguyên vì trả về NoContent
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteLocal(int id)
    {
        var local = await _context.Locals.FindAsync(id);
        if (local == null)
        {
            return NotFound();
        }

        _context.Locals.Remove(local);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // POST: api/locals/5/images
    [HttpPost("{id}/images")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<LocalImageDto>> UploadLocalImage(int id, IFormFile file) // <--- BỎ [FromForm] Ở ĐÂY
    {
        // Toàn bộ code bên trong giữ nguyên
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded.");
        }

        var local = await _context.Locals.FindAsync(id);
        if (local == null)
        {
            return NotFound("Local not found.");
        }

        // ... phần còn lại của code giữ nguyên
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