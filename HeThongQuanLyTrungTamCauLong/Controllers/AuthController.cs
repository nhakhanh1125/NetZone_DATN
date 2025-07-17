using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Web;
namespace ASM.API.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;


        // Trong AuthController:
        private readonly IWebHostEnvironment _environment;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration configuration,
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            IEmailSender emailSender)     // ← inject IWebHostEnvironment
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _context = context;
            _environment = environment;           // ← gán vào field
            _emailSender = emailSender;
        }

        [Authorize]
        [HttpPost("upload-avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile avatar)
        {
            if (avatar == null || avatar.Length == 0)
                return BadRequest("Chưa chọn file.");

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            // Đường dẫn wwwroot/uploads/avatars
            var uploadsFolder = Path.Combine(_environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads", "avatars");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var ext = Path.GetExtension(avatar.FileName);
            var fileName = $"{userId}{ext}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await avatar.CopyToAsync(stream);
            }

            // Cập nhật URL trong DB
            var user = await _userManager.FindByIdAsync(userId);
            user.AvatarUrl = $"/uploads/avatars/{fileName}";
            await _userManager.UpdateAsync(user);

            return Ok(user.AvatarUrl);
        }
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Tạo user mới từ model đăng ký
            var user = new ApplicationUser
            {

                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                DateOfBirth = model.DateOfBirth,
                Gender = model.Gender,
                PhoneNumber = model.PhoneNumber  // Gán số điện thoại
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                // Trả về lỗi nếu đăng ký thất bại
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "Student");

            return Ok(new { message = "Đăng ký thành công!" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return Unauthorized(new { message = "Sai email hoặc mật khẩu!" });
            if (!user.IsActive)
            {
                return Unauthorized(new { message = "Tài khoản của bạn đã bị khóa." });
            }
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, false, false);
            if (!result.Succeeded)
                return Unauthorized(new { message = "Sai email hoặc mật khẩu!" });
            var roles = await _userManager.GetRolesAsync(user);
            var roleName = roles.FirstOrDefault() ?? "";
            var token = GenerateJwtToken(user, roleName);
            return Ok(new
            {
                token,
                role = roleName,
                username = user.UserName,
                userId = user.Id
            });

        }


        private string GenerateJwtToken(ApplicationUser user, string roleName)
        {
            var claims = new[]
            {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim("FullName", user.FullName),
        new Claim(ClaimTypes.Role, roleName)
    };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // Lấy thông tin cá nhân của user hiện tại
        // DTO để trả về thông tin profile
    
        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            // 1. Lấy claim NameIdentifier hoặc sub
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)
                              ?? User.FindFirst(JwtRegisteredClaimNames.Sub);
            if (userIdClaim is null)
            {
                return Unauthorized(new { message = "Token không chứa user id." });
            }

            // 2. Parse Guid an toàn
            if (!Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { message = "User id không hợp lệ trong token." });
            }

            // 3. Lấy user từ database
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user is null)
            {
                return NotFound(new { message = "User không tồn tại." });
            }

            // 4. Lấy role (nếu có)
            var roles = await _userManager.GetRolesAsync(user);
            var roleName = roles.FirstOrDefault();

            // 5. Map sang DTO và trả về
            var profile = new UserProfileDto
            {
                Id = user.Id,
                FullName = user.FullName ?? "",
                Email = user.Email ?? "",
                AvatarUrl = user.AvatarUrl ,
                PhoneNumber = user.PhoneNumber,
                Gender = user.Gender,
                DateOfBirth = user.DateOfBirth,
                RoleName = roleName
            };

            return Ok(profile);
        }



        // Cập nhật thông tin cá nhân
        [Authorize]
        [HttpPut("UpdateProfile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)
                            ?? User.FindFirst(JwtRegisteredClaimNames.Sub);
            if (userId is null)
            {
                return Unauthorized(new { message = "Token không chứa user id." });
            }
            var user = await _userManager.FindByIdAsync(userId.Value);
            if (user == null)
                return NotFound();

            // Kiểm tra trùng email
            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null && existingUser.Id != user.Id)
                return BadRequest(new { message = "Email đã tồn tại." });
            if (ModelState.IsValid)
            {
                user.FullName = model.FullName;
                user.Email = model.Email;
                user.Gender = model.Gender;
                user.DateOfBirth = model.DateOfBirth;

                user.PhoneNumber = model.PhoneNumber;
            }
            else
            {
                return BadRequest(ModelState);
            }
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Thông tin cá nhân đã được cập nhật thành công." });
        }

        // Đổi mật khẩu
        [HttpPost("changepassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            Console.WriteLine("changePass called");
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (model.NewPassword != model.ConfirmPassword)
                return BadRequest(new { message = "Mật khẩu mới và xác nhận mật khẩu không khớp." });

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Mật khẩu đã được thay đổi thành công." });
        }
        //[Authorize]
        //[HttpGet("me")]
        //public async Task<ActionResult<PersonalInfoDto>> GetPersonalInfo()
        //{
        //    var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //    if (!Guid.TryParse(userIdString, out var userId))
        //    {
        //        return BadRequest("Invalid user ID.");
        //    }

        //    var user = await _context.Users
        //        .FirstOrDefaultAsync(u => u.Id == userId);

        //    if (user == null)
        //    {
        //        return NotFound("User not found.");
        //    }


        //    return Ok();
        //}

        //[HttpPut("me")]
        //public async Task<IActionResult> UpdatePersonalInfo(PersonalInfoDto dto)
        //{
        //    var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //    if (!Guid.TryParse(userIdString, out var userId))
        //    {
        //        return BadRequest("Invalid user ID.");
        //    }

        //    var user = await _context.Users
        //        .FirstOrDefaultAsync(u => u.Id == userId);

        //    if (user == null)
        //    {
        //        return NotFound("User not found.");
        //    }

        //    user.FullName = dto.FullName;
        //    user.DateOfBirth = dto.DateOfBirth;


        //    if (user.Email != dto.Email)
        //        user.Email = dto.Email;





        //        await _context.SaveChangesAsync();
        //        return NoContent();
        //    }
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto forgotPasswordDto)
        {
            var user = await _userManager.FindByEmailAsync(forgotPasswordDto.Email);
            if (user == null)
            {
                return Ok(new { message = "Nếu email của bạn tồn tại trong hệ thống, chúng tôi đã gửi một link để reset mật khẩu." });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = HttpUtility.UrlEncode(token);

            var resetLink = $"https://localhost:7263/reset-password?email={user.Email}&token={encodedToken}";

            await _emailSender.SendEmailAsync(
                forgotPasswordDto.Email,
                "Yêu cầu reset mật khẩu",
                $"Vui lòng reset mật khẩu của bạn bằng cách <a href='{resetLink}'>nhấn vào đây</a>.");

            return Ok(new { message = "Nếu email của bạn tồn tại trong hệ thống, chúng tôi đã gửi một link để reset mật khẩu." });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto resetPasswordDto)
        {
            var user = await _userManager.FindByEmailAsync(resetPasswordDto.Email);
            if (user == null)
            {
                return BadRequest(new { message = "Yêu cầu không hợp lệ." });
            }

            // SỬA LỖI: Bỏ dòng giải mã token ở đây.
            // var decodedToken = HttpUtility.UrlDecode(resetPasswordDto.Token);

            // Dùng token trực tiếp từ DTO vì Blazor đã tự động giải mã nó.
            var result = await _userManager.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.Password);

            if (result.Succeeded)
            {
                return Ok(new { message = "Mật khẩu của bạn đã được reset thành công." });
            }

            // Trả về lỗi cụ thể từ Identity để dễ debug hơn (nếu muốn)
            // Ví dụ: "Invalid token."
            return BadRequest(result.Errors);
        }
        public class ForgotPasswordDto
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }
        }
        public class ResetPasswordDto
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            public string Token { get; set; }

            [Required]
            [StringLength(100, MinimumLength = 6)]
            public string Password { get; set; }
        }
    }
}
