using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.Models
{
    public class RecurrencePatternDto
    {
        public int Id { get; set; }
        public int CourseClassId { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsSingleUse { get; set; } 
    }

    public class AttendanceDto
    {
        public int ScheduleId { get; set; }
        public Guid StudentId { get; set; }
        public string FullName { get; set; }
        public bool IsPresent { get; set; }
    }


    public class CreateRecurrencePatternDto
    {
        // Không có Id vì mới tạo
        public int CourseClassId { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
    }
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

    public class UserProfileDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string Country { get; set; }
        public string AvatarUrl { get; set; }
        public string RoleName { get; set; }
    }
    public class UpdateProfileModel
    {
        [Required] public string FullName { get; set; }
        [Required, EmailAddress] public string Email { get; set; }
        [Phone] public string PhoneNumber { get; set; }
        [Required] public string Gender { get; set; }
        [Required] public DateTime? DateOfBirth { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string Country { get; set; }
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
  

}
