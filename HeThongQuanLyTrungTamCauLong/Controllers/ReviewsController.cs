using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

[Route("api/reviews")]
[ApiController]
public class ReviewsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // API để lấy tất cả đánh giá của một khóa học
    [HttpGet("course/{courseId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviewsForCourse(int courseId)
    {
        var reviews = await _context.CourseReviews
          .Where(r => r.CourseId == courseId)
            .Include(r => r.Student) // Nối bảng để lấy thông tin học viên
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                StudentName = r.Student.FullName,
                StudentAvatarUrl = r.Student.AvatarUrl
            })
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return Ok(reviews);
    }
}