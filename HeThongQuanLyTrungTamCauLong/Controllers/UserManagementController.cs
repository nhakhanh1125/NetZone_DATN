using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace NETZONE_BackEnd.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserManagementController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public UserManagementController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        // 🔍 Tìm kiếm người dùng theo vai trò + keyword
        [HttpGet("search")]
        public async Task<IActionResult> SearchUsers([FromQuery] string? keyword, [FromQuery] string? type)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
                query = query.Where(u => u.FullName.Contains(keyword) || u.Email.Contains(keyword));

            if (!string.IsNullOrEmpty(type) && Enum.TryParse<UserType>(type, out var userType))
                query = query.Where(u => u.UserType == userType);

            var result = await query
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    UserType = u.UserType, // ✅ dùng enum trực tiếp
                    IsActive = u.IsActive
                })

                .ToListAsync();

            return Ok(result);
        }


        // ➕ Thêm người dùng
        [HttpPost("add")]
        public async Task<IActionResult> AddUser([FromBody] UserDto dto)
        {
            if (await _userManager.FindByEmailAsync(dto.Email) != null)
                return BadRequest("Email đã tồn tại.");

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                FullName = dto.FullName,
                Email = dto.Email,
                UserName = dto.Email,
                NormalizedEmail = dto.Email.ToUpper(),
                NormalizedUserName = dto.Email.ToUpper(),
                PhoneNumber = dto.PhoneNumber,
                Gender = dto.Gender,
                Address = dto.Address,
                City = dto.City,
                Country = dto.Country,
                DateOfBirth = dto.DateOfBirth,
                UserType = dto.UserType,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Tạo user với password
            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            // Gán vai trò
            string roleName = dto.UserType.ToString();
            await _userManager.AddToRoleAsync(user, roleName);

            return Ok(new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.UserType,
                user.IsActive
            });
        }



        // ✏️ Sửa thông tin người dùng
        [HttpPut("edit/{id}")]
        public async Task<IActionResult> EditUser(Guid id, [FromBody] UserDto updatedDto)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return NotFound(new { Message = "Không tìm thấy người dùng." });

            // Cập nhật thông tin người dùng
            user.FullName = updatedDto.FullName;
            user.Email = updatedDto.Email;
            user.UserName = updatedDto.Email; // Update cả UserName nếu cần
            user.Gender = updatedDto.Gender;
            user.Address = updatedDto.Address;
            user.City = updatedDto.City;
            user.Country = updatedDto.Country;
            user.UserType = updatedDto.UserType;
            user.DateOfBirth = updatedDto.DateOfBirth;
            user.PhoneNumber = updatedDto.PhoneNumber;

            // Cập nhật mật khẩu nếu có (chỉ khi thêm mới, bạn KHÔNG nên reset ở đây trừ khi có yêu cầu)
            // Nếu bạn muốn reset, hãy sử dụng ResetPasswordAsync() với token

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                return Ok(new { Message = "Cập nhật người dùng thành công." });
            }
            else
            {
                return BadRequest(result.Errors);
            }
        }


        // ❌ Cho nghỉ việc / khóa tài khoản
        [HttpPut("deactivate/{id}")]
        public async Task<IActionResult> DeactivateUser(Guid id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.IsActive = false;
            user.TerminatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(new { Message = "Người dùng đã được cho nghỉ việc." });
        }

        // 📅 Xem lịch đặt sân của học viên
        [HttpGet("booking-history/{userId}")]
        public async Task<IActionResult> GetCourtBookingHistory(Guid userId)
        {
            var bookings = await _context.CourtBookings
                .Include(cb => cb.Court)
                .Where(cb => cb.UserId == userId)
                .OrderByDescending(cb => cb.BookingDate)
                .Select(cb => new
                {
                    cb.Id,
                    cb.BookingDate,
                    cb.StartTime,
                    cb.EndTime,
                    CourtName = cb.Court.Name,
                    cb.Status // ✅ Đã hợp lệ
                })
                .ToListAsync();

            return Ok(bookings);
        }

    }
}
