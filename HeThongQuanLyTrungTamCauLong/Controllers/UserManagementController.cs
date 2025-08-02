using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization; // Cần cho [Authorize]
using NETZONE_BackEnd.Data; // Đảm bảo đúng namespace của DbContext
using NETZONE_Shared.Models; // Đảm bảo đúng namespace của ApplicationUser, IdentityRole<Guid>
using NETZONE_Shared.DTOs;


namespace NETZONE_BackEnd.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    //[Authorize(Roles = "Admin")] // Bảo vệ toàn bộ Controller, chỉ Admin mới có quyền truy cập
    public class UserManagementController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole<Guid>> _roleManager;

        public UserManagementController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole<Guid>> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // --- GET: api/UserManagement/search ---
        /// <summary>
        /// Tìm kiếm người dùng theo từ khóa (FullName, Email) và/hoặc vai trò.
        /// </summary>
        /// <param name="keyword">Từ khóa tìm kiếm (tên đầy đủ hoặc email).</param>
        /// <param name="roleName">Tên vai trò để lọc (ví dụ: "Student", "Coach", "Admin").</param>
        /// <returns>Danh sách UserDto.</returns>
        [HttpGet("search")]
        public async Task<IActionResult> SearchUsers([FromQuery] string? keyword, [FromQuery] string? roleName)
        {
            // Bắt đầu từ IQueryable của UserManager để tận dụng các tính năng của Identity
            var query = _userManager.Users.AsQueryable();

            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(u => u.FullName != null && u.FullName.Contains(keyword) ||
                                         u.Email != null && u.Email.Contains(keyword));
            }

            var users = await query.ToListAsync(); // Thực thi truy vấn ban đầu

            var userDtos = new List<UserDto>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user); // Lấy vai trò của từng người dùng
                string userRoleName = roles.FirstOrDefault() ?? string.Empty; // Lấy vai trò đầu tiên

                // Chỉ thêm vào danh sách nếu roleName được chỉ định khớp hoặc không có roleName nào được chỉ định
                if (string.IsNullOrEmpty(roleName) || userRoleName.Equals(roleName, StringComparison.OrdinalIgnoreCase))
                {
                    userDtos.Add(new UserDto
                    {
                        Id = user.Id,
                        FullName = user.FullName ?? string.Empty,
                        Email = user.Email ?? string.Empty,
                        PhoneNumber = user.PhoneNumber,
                        Gender = user.Gender,
                        Address = user.Address,
                        City = user.City,
                        Country = user.Country,
                        DateOfBirth = user.DateOfBirth,
                        RoleName = userRoleName,
                        IsActive = user.IsActive,
                        IsApproved = user.IsApproved, // Đảm bảo trả về trạng thái duyệt
                        ApprovedAt = user.ApprovedAt, // Đảm bảo trả về thời điểm duyệt
                        AvatarUrl = user.AvatarUrl
                    });
                }
            }
            return Ok(userDtos);
        }

        // --- GET: api/UserManagement/{id} ---
        /// <summary>
        /// Lấy thông tin chi tiết của một người dùng theo ID.
        /// </summary>
        /// <param name="id">ID của người dùng.</param>
        /// <returns>UserDto của người dùng.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound("Không tìm thấy người dùng.");
            }

            var roles = await _userManager.GetRolesAsync(user);
            string userRoleName = roles.FirstOrDefault() ?? string.Empty;

            var userDto = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Gender = user.Gender,
                Address = user.Address,
                City = user.City,
                Country = user.Country,
                DateOfBirth = user.DateOfBirth,
                RoleName = userRoleName,
                IsActive = user.IsActive,
                IsApproved = user.IsApproved,
                ApprovedAt = user.ApprovedAt
            };
            return Ok(userDto);
        }


        // --- POST: api/UserManagement/add ---
        /// <summary>
        /// Thêm người dùng mới (có vai trò).
        /// </summary>
        /// <param name="dto">Thông tin người dùng cần thêm.</param>
        /// <returns>UserDto của người dùng đã thêm.</returns>
        [HttpPost("add")]
        public async Task<IActionResult> AddUser([FromBody] UserDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (await _userManager.FindByEmailAsync(dto.Email) != null)
                return BadRequest("Email đã tồn tại.");

            // Kiểm tra xem tên vai trò có hợp lệ không
            if (string.IsNullOrEmpty(dto.RoleName))
                return BadRequest("Tên vai trò không được để trống.");

            if (!await _roleManager.RoleExistsAsync(dto.RoleName))
                return BadRequest($"Vai trò '{dto.RoleName}' không tồn tại.");

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), // Tạo ID mới cho user
                FullName = dto.FullName,
                Email = dto.Email,
                UserName = dto.Email, // UserName thường được đặt giống Email cho dễ quản lý
                NormalizedEmail = dto.Email.ToUpper(),
                NormalizedUserName = dto.Email.ToUpper(),
                PhoneNumber = dto.PhoneNumber,
                Gender = dto.Gender,
                Address = dto.Address,
                City = dto.City,
                Country = dto.Country,
                DateOfBirth = dto.DateOfBirth,
                IsActive = true, // Mặc định là active khi thêm mới
                IsApproved = false, // Mặc định chưa được duyệt khi thêm mới
                CreatedAt = DateTime.UtcNow
            };

            // Tạo user với password
            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            // Gán vai trò
            await _userManager.AddToRoleAsync(user, dto.RoleName);

            // Trả về DTO với các thông tin đã cập nhật
            return CreatedAtAction(nameof(GetUserById), new { id = user.Id }, new UserDto
            {
                Id = user.Id,
                FullName = user.FullName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Gender = user.Gender,
                Address = user.Address,
                City = user.City,
                Country = user.Country,
                DateOfBirth = user.DateOfBirth,
                RoleName = dto.RoleName,
                IsActive = user.IsActive,
                IsApproved = user.IsApproved,
                ApprovedAt = user.ApprovedAt
            });
        }

        // --- PUT: api/UserManagement/edit/{id} ---
        /// <summary>
        /// Cập nhật thông tin và vai trò của người dùng.
        /// </summary>
        /// <param name="id">ID của người dùng cần cập nhật.</param>
        /// <param name="updatedDto">Thông tin người dùng đã cập nhật.</param>
        /// <returns>HTTP 200 OK nếu thành công, hoặc BadRequest/NotFound.</returns>
        [HttpPut("edit/{id}")]
        public async Task<IActionResult> EditUser(Guid id, [FromBody] UserDto updatedDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return NotFound(new { Message = "Không tìm thấy người dùng." });

            // Kiểm tra trùng email (nếu email thay đổi)
            if (user.Email != updatedDto.Email)
            {
                var existingUserWithNewEmail = await _userManager.FindByEmailAsync(updatedDto.Email);
                if (existingUserWithNewEmail != null && existingUserWithNewEmail.Id != user.Id)
                    return BadRequest(new { message = "Email đã tồn tại cho người dùng khác." });
            }

            // Kiểm tra vai trò mới
            if (string.IsNullOrEmpty(updatedDto.RoleName))
                return BadRequest("Tên vai trò không được để trống.");
            if (!await _roleManager.RoleExistsAsync(updatedDto.RoleName))
                return BadRequest($"Vai trò '{updatedDto.RoleName}' không tồn tại.");

            // Cập nhật thông tin người dùng
            user.FullName = updatedDto.FullName;
            user.Email = updatedDto.Email;
            user.UserName = updatedDto.Email; // Cập nhật UserName nếu email thay đổi
            user.PhoneNumber = updatedDto.PhoneNumber;
            user.Gender = updatedDto.Gender;
            user.Address = updatedDto.Address;
            user.City = updatedDto.City;
            user.Country = updatedDto.Country;
            user.DateOfBirth = updatedDto.DateOfBirth;
            // IsActive và IsApproved được cập nhật qua các endpoint riêng hoặc nếu bạn muốn cho phép cập nhật tại đây

            // Cập nhật vai trò
            var currentRoles = await _userManager.GetRolesAsync(user);
            string newRoleName = updatedDto.RoleName;

            // Xóa vai trò cũ không khớp với vai trò mới
            var rolesToRemove = currentRoles.Where(r => !r.Equals(newRoleName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (rolesToRemove.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
                if (!removeResult.Succeeded)
                    return BadRequest(removeResult.Errors);
            }

            // Thêm vai trò mới nếu người dùng chưa có
            if (!currentRoles.Contains(newRoleName, StringComparer.OrdinalIgnoreCase))
            {
                var addResult = await _userManager.AddToRoleAsync(user, newRoleName);
                if (!addResult.Succeeded)
                    return BadRequest(addResult.Errors);
            }

            // Cập nhật user trong UserManager
            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
                return BadRequest(updateResult.Errors);

            return Ok(new { Message = "Cập nhật người dùng thành công." });
        }

        // --- PUT: api/UserManagement/deactivate/{id} ---
        /// <summary>
        /// Khóa/hủy kích hoạt tài khoản người dùng.
        /// </summary>
        /// <param name="id">ID của người dùng cần khóa.</param>
        /// <returns>HTTP 200 OK nếu thành công.</returns>
        [HttpPut("deactivate/{id}")]
        public async Task<IActionResult> DeactivateUser(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return NotFound("Không tìm thấy người dùng.");

            if (!user.IsActive)
                return BadRequest("Người dùng đã bị khóa/hủy kích hoạt rồi.");

            user.IsActive = false;
            user.TerminatedAt = DateTime.UtcNow; // Ghi lại thời điểm hủy kích hoạt

            var result = await _userManager.UpdateAsync(user); // Dùng UserManager để lưu thay đổi

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { Message = "Người dùng đã được hủy kích hoạt thành công." });
        }

        // --- PUT: api/UserManagement/activate/{id} ---
        /// <summary>
        /// Kích hoạt lại tài khoản người dùng.
        /// </summary>
        /// <param name="id">ID của người dùng cần kích hoạt.</param>
        /// <returns>HTTP 200 OK nếu thành công.</returns>
        [HttpPut("activate/{id}")]
        public async Task<IActionResult> ActivateUser(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return NotFound("Không tìm thấy người dùng.");

            if (user.IsActive)
                return BadRequest("Người dùng đã được kích hoạt rồi.");

            user.IsActive = true;
            user.TerminatedAt = null; // Xóa thời điểm hủy kích hoạt nếu có

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { Message = "Người dùng đã được kích hoạt lại thành công." });
        }

        // --- PUT: api/UserManagement/approve/{id} ---
        /// <summary>
        /// Duyệt tài khoản của một người dùng (học viên, huấn luyện viên, v.v.).
        /// </summary>
        /// <param name="id">ID của người dùng cần duyệt.</param>
        /// <returns>HTTP 204 No Content nếu thành công, hoặc lỗi nếu không tìm thấy/đã duyệt.</returns>
        [HttpPut("approve/{id}")]
        public async Task<IActionResult> ApproveUser(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound("Không tìm thấy người dùng.");
            }

            if (user.IsApproved)
            {
                return BadRequest("Người dùng này đã được duyệt trước đó.");
            }

            user.IsApproved = true;
            user.ApprovedAt = DateTime.UtcNow; // Ghi lại thời điểm duyệt

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return NoContent(); // 204 No Content
        }

        // --- PUT: api/UserManagement/unapprove/{id} ---
        /// <summary>
        /// Hủy duyệt tài khoản của một người dùng.
        /// </summary>
        /// <param name="id">ID của người dùng cần hủy duyệt.</param>
        /// <returns>HTTP 204 No Content nếu thành công, hoặc lỗi nếu không tìm thấy/chưa duyệt.</returns>
        [HttpPut("unapprove/{id}")]
        public async Task<IActionResult> UnapproveUser(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                return NotFound("Không tìm thấy người dùng.");
            }

            if (!user.IsApproved)
            {
                return BadRequest("Người dùng này chưa được duyệt.");
            }

            user.IsApproved = false;
            user.ApprovedAt = null; // Xóa thời điểm duyệt

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return NoContent();
        }

        // --- GET: api/UserManagement/booking-history/{userId} ---
        /// <summary>
        /// Xem lịch sử đặt sân của một người dùng.
        /// </summary>
        /// <param name="userId">ID của người dùng.</param>
        /// <returns>Danh sách lịch sử đặt sân.</returns>
        [HttpGet("booking-history/{userId}")]
        public async Task<IActionResult> GetCourtBookingHistory(Guid userId)
        {
            var userExists = await _userManager.FindByIdAsync(userId.ToString());
            if (userExists == null)
            {
                return NotFound("Người dùng không tồn tại.");
            }

            var bookings = await _context.CourtBookings
                .Include(cb => cb.Court) // Đảm bảo Court được load để lấy tên
                .Where(cb => cb.UserId == userId)
                .OrderByDescending(cb => cb.BookingDate)
                .Select(cb => new
                {
                    cb.Id,
                    cb.BookingDate,
                    cb.StartTime,
                    cb.EndTime,
                    CourtName = cb.Court != null ? cb.Court.Name : "N/A", // Xử lý null
                    cb.Status
                })
                .ToListAsync();

            if (!bookings.Any())
            {
                return NotFound("Người dùng này chưa có lịch sử đặt sân.");
            }

            return Ok(bookings);
        }

        [HttpGet("details/{id}")]
        public async Task<IActionResult> GetUserDetailsForAdmin(Guid id)
        {
            var user = await _userManager.Users
                .Include(u => u.CourtBookings!).ThenInclude(cb => cb.Court)
                .Include(u => u.CourseRegistrations!).ThenInclude(cr => cr.CourseClass).ThenInclude(cc => cc.Course)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound("Không tìm thấy người dùng.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            var userDetailDto = new AdminUserDetailDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                AvatarUrl = user.AvatarUrl,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                RoleName = roles.FirstOrDefault() ?? "N/A",
                DateOfBirth = user.DateOfBirth, 
                Gender = user.Gender,

                BookingHistory = user.CourtBookings!.Select(cb => new BookingHistoryDto
                {
                    BookingId = cb.Id,
                    CourtName = cb.Court.Name,
                    BookingDate = cb.BookingDate,
                    TimeSlot = $"{cb.StartTime:hh\\:mm} - {cb.EndTime:hh\\:mm}",
                    Price = cb.Price,
                    Status = cb.Status.ToString()
                }).OrderByDescending(b => b.BookingDate).ToList(),

                RegistrationHistory = user.CourseRegistrations!.Select(cr => new RegistrationHistoryDto
                {
                    RegistrationId = cr.Id,
                    CourseName = cr.CourseClass.Course.Name,
                    ClassName = cr.CourseClass.Name,
                    RegisteredAt = cr.RegisteredAt,
                    Status = cr.Status
                }).OrderByDescending(r => r.RegisteredAt).ToList()
            };

            return Ok(userDetailDto);
        }
    }
}