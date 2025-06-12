using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace NetZone_FrontEnd.Models
{

    [NotMapped]
    public class ChangePasswordModel
    {
        [Required]
        public string OldPassword { get; set; }
        [Required]
        public string NewPassword { get; set; }
        [Required]
        public string ConfirmPassword { get; set; }
    }
    [NotMapped]
    public class LoginModel
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }

    [NotMapped]
    public class UpdateProfileModel
    {
        public string FullName { get; set; } = "";
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Email { get; set; } = "";
        public string? PhoneNumber { get; set; }
    }
    [NotMapped]
    public class RegisterModel
    {
        public string? FullName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string PhoneNumber { get; set; }
        public string Gender { get; set; }
    }

    public class PersonalInfoDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; }

        public DateTime DateOfBirth { get; set; }
        public string Email { get; set; }

        public List<string> PhoneNumbers { get; set; } = new();
        public List<string> Addresses { get; set; } = new();
    }
    public class UserProfileDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? AvatarUrl { get; set; }
        public string? RoleName { get; set; }
    }

}
