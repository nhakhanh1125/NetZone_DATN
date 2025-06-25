using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic; // Thêm dòng này

namespace NETZONE_BackEnd.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserManagementController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager; // Cần RoleManager để quản lý vai trò

        public UserManagementController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole<Guid>> roleManager) // Inject RoleManager vào đây
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager; // Gán RoleManager
        }

        // 🔍 Tìm kiếm người dùng theo vai trò + keyword
        [HttpGet("search")]
        public async Task<IActionResult> SearchUsers([FromQuery] string? keyword, [FromQuery] string? roleName) // Thay đổi 'type' thành 'roleName'
        {
            var query = _userManager.Users.AsQueryable(); // Bắt đầu từ _userManager.Users để dễ dàng lấy vai trò

            if (!string.IsNullOrEmpty(keyword))
                query = query.Where(u => u.FullName.Contains(keyword) || u.Email.Contains(keyword));

            var users = await query.ToListAsync(); // Lấy tất cả người dùng trước

            var userDtos = new List<UserDto>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user); // Lấy vai trò của từng người dùng
                string userRoleName = roles.FirstOrDefault(); // Lấy vai trò đầu tiên (giả sử mỗi người dùng chỉ có 1 vai trò chính)

                // Chỉ thêm vào nếu roleName được chỉ định khớp hoặc không có roleName nào được chỉ định
                if (string.IsNullOrEmpty(roleName) || userRoleName?.Equals(roleName, StringComparison.OrdinalIgnoreCase) == true)
                {
                    userDtos.Add(new UserDto
                    {
                        Id = user.Id,
                        FullName = user.FullName,
                        Email = user.Email,
                        RoleName = userRoleName, // Gán tên vai trò vào DTO
                        IsActive = user.IsActive
                    });
                }
            }

            // Nếu có từ khóa và vai trò cụ thể, chúng ta lọc lại
            // Lý do lấy tất cả và lọc sau là để GetRolesAsync có thể thực hiện
            // Kỹ thuật này có thể không tối ưu cho tập dữ liệu lớn.
            // Nếu hiệu suất là vấn đề, bạn có thể cần một view/store procedure hoặc EF Core query phức tạp hơn để JOIN Roles.
            if (!string.IsNullOrEmpty(keyword) || !string.IsNullOrEmpty(roleName))
            {
                // Không cần lọc lại ở đây nếu đã lọc trong vòng lặp.
                // Tuy nhiên, việc lọc theo vai trò trong GetRolesAsync không phải là một phần của LINQ to Entities
                // nên nó phải được thực hiện sau khi dữ liệu đã ở trong bộ nhớ.
            }


            return Ok(userDtos);
        }


        // ➕ Thêm người dùng
        [HttpPost("add")]
        public async Task<IActionResult> AddUser([FromBody] UserDto dto)
        {
            if (await _userManager.FindByEmailAsync(dto.Email) != null)
                return BadRequest("Email đã tồn tại.");

            // Kiểm tra xem tên vai trò có hợp lệ không
            if (string.IsNullOrEmpty(dto.RoleName))
            {
                return BadRequest("Tên vai trò không được để trống.");
            }
            if (!await _roleManager.RoleExistsAsync(dto.RoleName))
            {
                // Tùy chọn: Nếu vai trò không tồn tại, bạn có thể trả về lỗi hoặc tạo vai trò mới
                // Trong ví dụ này, tôi sẽ trả về lỗi để đảm bảo vai trò phải được định nghĩa trước
                return BadRequest($"Vai trò '{dto.RoleName}' không tồn tại.");
            }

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
                // Không gán UserType nữa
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
            await _userManager.AddToRoleAsync(user, dto.RoleName);

            return Ok(new
            {
                user.Id,
                user.FullName,
                user.Email,
                RoleName = dto.RoleName, // Trả về tên vai trò đã gán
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

            // Kiểm tra xem tên vai trò mới có hợp lệ không
            if (string.IsNullOrEmpty(updatedDto.RoleName))
            {
                return BadRequest("Tên vai trò không được để trống.");
            }
            if (!await _roleManager.RoleExistsAsync(updatedDto.RoleName))
            {
                return BadRequest($"Vai trò '{updatedDto.RoleName}' không tồn tại.");
            }

            // Lưu trữ email cũ để kiểm tra thay đổi
            string oldEmail = user.Email;

            // Cập nhật thông tin người dùng
            user.FullName = updatedDto.FullName;
            user.Email = updatedDto.Email;
            user.UserName = updatedDto.Email; // Cập nhật cả UserName nếu cần
            user.Gender = updatedDto.Gender;
            user.Address = updatedDto.Address;
            user.City = updatedDto.City;
            user.Country = updatedDto.Country;
            user.DateOfBirth = updatedDto.DateOfBirth;
            user.PhoneNumber = updatedDto.PhoneNumber;
            // Không cập nhật UserType nữa

            // --- Cập nhật vai trò (Role) của người dùng ---
            var currentRoles = await _userManager.GetRolesAsync(user);
            string newRoleName = updatedDto.RoleName; // Lấy tên vai trò mới từ DTO

            // Xóa các vai trò hiện tại không phải là vai trò mới
            var rolesToRemove = currentRoles.Where(r => !r.Equals(newRoleName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (rolesToRemove.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
                if (!removeResult.Succeeded)
                {
                    return BadRequest(removeResult.Errors);
                }
            }

            // Thêm vai trò mới nếu người dùng chưa có
            if (!currentRoles.Contains(newRoleName, StringComparer.OrdinalIgnoreCase))
            {
                var addResult = await _userManager.AddToRoleAsync(user, newRoleName);
                if (!addResult.Succeeded)
                {
                    return BadRequest(addResult.Errors);
                }
            }
            // --- Kết thúc cập nhật vai trò ---

            // Cập nhật User trong UserManager (sẽ lưu các thay đổi về email, FullName, v.v.)
            var updateResult = await _userManager.UpdateAsync(user);

            if (updateResult.Succeeded)
            {
                // Nếu email thay đổi, UserManager thường xử lý NormalizedEmail/UserName.
                // Nếu bạn có quy trình xác thực email sau khi thay đổi, hãy thêm vào đây.
                // Ví dụ: user.EmailConfirmed = false; và gửi email xác nhận mới.
                // Trong trường hợp quản trị viên cập nhật, thường tự động coi là xác nhận.
                if (oldEmail != updatedDto.Email)
                {
                    user.EmailConfirmed = true; // Giả sử tự động xác nhận khi admin cập nhật
                    await _userManager.UpdateAsync(user);
                }
                return Ok(new { Message = "Cập nhật người dùng thành công." });
            }
            else
            {
                return BadRequest(updateResult.Errors);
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
                    cb.Status
                })
                .ToListAsync();

            return Ok(bookings);
        }
    }
}