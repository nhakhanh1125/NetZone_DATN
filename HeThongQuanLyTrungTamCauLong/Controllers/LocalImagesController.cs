using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using System.IO;

    [Route("api/[controller]")]
    [ApiController]
    public class LocalImagesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public LocalImagesController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // DELETE: api/localimages/5
        // API MỚI: Xóa một ảnh cụ thể
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteLocalImage(int id)
        {
            var localImage = await _context.LocalImages.FindAsync(id);
            if (localImage == null)
            {
                return NotFound();
            }

            // 1. Xóa file vật lý trên server
            try
            {
                // Chuyển đổi từ URL sang đường dẫn vật lý
                var relativePath = localImage.ImageUrl.TrimStart('/');
                var physicalPath = Path.Combine(_webHostEnvironment.WebRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));

                if (System.IO.File.Exists(physicalPath))
                {
                    System.IO.File.Delete(physicalPath);
                }
            }
            catch (Exception ex)
            {
                // Ghi lại log lỗi nếu cần, nhưng vẫn tiếp tục để xóa record trong DB
                Console.WriteLine($"Error deleting physical file: {ex.Message}");
            }

            // 2. Xóa record trong database
            _context.LocalImages.Remove(localImage);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
