using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

// DTO cho việc Upload
public class DocumentUploadDto
{
    [Required]
    public IFormFile File { get; set; }
    [Required]
    public int CourseClassId { get; set; }
    public string? Description { get; set; }
}

[Route("api/documents")]
[ApiController]
public class TeachingDocumentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    public TeachingDocumentsController(ApplicationDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<TeachingDocumentDto>>> GetAllDocuments()
    {
        var documents = await _context.TeachingDocuments
            .Include(d => d.Uploader)
            .Include(d => d.CourseClass) // Nối bảng để lấy tên lớp
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new TeachingDocumentDto
            {
                Id = d.Id,
                FileName = d.FileName,
                Description = d.Description,
                FileSize = d.FileSize,
                UploadedAt = d.UploadedAt,
                UploaderName = d.Uploader.FullName,
                // Thêm tên lớp vào DTO để hiển thị
                ClassName = d.CourseClass.Name,
                FileUrl = d.FilePath
            }).ToListAsync();

        return Ok(documents);
    }

    // SỬA LẠI: Chỉ Admin được upload
    [HttpPost("upload")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UploadDocument([FromForm] DocumentUploadDto dto)
    {
        if (dto.File == null || dto.File.Length == 0)
            return BadRequest("Chưa có file nào được chọn.");

        var uploaderId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "documents");
        Directory.CreateDirectory(uploadsDir);
        var fileExt = Path.GetExtension(dto.File.FileName);
        var uniqueFileName = $"{Guid.NewGuid()}{fileExt}";
        var filePath = Path.Combine(uploadsDir, uniqueFileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await dto.File.CopyToAsync(stream);
        }

        var document = new TeachingDocument
        {
            FileName = dto.File.FileName,
            Description = dto.Description,
            FilePath = Path.Combine("uploads", "documents", uniqueFileName),
            ContentType = dto.File.ContentType,
            FileSize = dto.File.Length,
            CourseClassId = dto.CourseClassId,
            UploaderId = uploaderId
        };
        _context.TeachingDocuments.Add(document);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Upload tài liệu thành công!" });
    }

    // SỬA LẠI: Chỉ Coach được xem
    [HttpGet("class/{classId}")]
    [Authorize(Roles = "Coach, Admin")]
    public async Task<ActionResult<IEnumerable<TeachingDocumentDto>>> GetDocumentsForClass(int classId)
    {
        var documents = await _context.TeachingDocuments
            .Where(d => d.CourseClassId == classId)
            .Include(d => d.Uploader)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new TeachingDocumentDto
            {
                Id = d.Id,
                FileName = d.FileName,
                Description = d.Description,
                FileSize = d.FileSize,
                FileType = d.ContentType,
                UploadedAt = d.UploadedAt,
                UploaderName = d.Uploader.FullName,
                FileUrl = d.FilePath
            }).ToListAsync();

        return Ok(documents);
    }

    // SỬA LẠI: Chỉ Admin được xóa
    [HttpDelete("{documentId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteDocument(int documentId)
    {
        var document = await _context.TeachingDocuments.FindAsync(documentId);
        if (document == null) return NotFound();

        var physicalPath = Path.Combine(_env.WebRootPath, document.FilePath);
        if (System.IO.File.Exists(physicalPath))
        {
            System.IO.File.Delete(physicalPath);
        }

        _context.TeachingDocuments.Remove(document);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}