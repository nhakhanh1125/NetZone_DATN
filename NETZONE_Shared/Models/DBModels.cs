using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.SqlServer.Management.Smo.Agent;

namespace NETZONE_Shared.Models
{
    #region Quản lý tài khoản
    public class UserDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; } // Chỉ dùng khi thêm mới
        public string? RoleName { get; set; } 

        public string? PhoneNumber { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Gender { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public bool IsActive { get; set; }
        public bool IsApproved { get; set; } // Trạng thái duyệt
        public DateTime? ApprovedAt { get; set; } // Thời điểm duyệt
    }



    // Bảng ApplicationUser: quản lý tài khoản người dùng, kế thừa IdentityUser để thêm thuộc tính tùy chỉnh
    public class ApplicationUser : IdentityUser<Guid>
    {
      
        public string? FullName { get; set; }
        public string? AvatarUrl { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsApproved { get; set; } = false;
       
        public DateTime? ApprovedAt { get; set; } // Thời điểm duyệt
        public DateTime? TerminatedAt { get; set; } // Ngày nghỉ việc (nếu có)
        public string? TerminationReason { get; set; } // Lý do nghỉ việc

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<IdentityUserRole<Guid>> UserRoles { get; set; } = new List<IdentityUserRole<Guid>>();
        // Dạy các lớp học
        public ICollection<CourseClass>? TeachingClasses { get; set; }

        // Giao dịch & thanh toán
        public ICollection<TransactionHistory>? Transactions { get; set; }
        public ICollection<Payment>? Payments { get; set; }

        // Thông báo
        public ICollection<Notification>? Notifications { get; set; }
        public ICollection<UserNotification>? UserNotifications { get; set; }

        // Đăng ký khóa học, điểm danh, đánh giá
        public ICollection<CourseRegistration>? CourseRegistrations { get; set; }
        public ICollection<Attendance>? Attendances { get; set; }
        public ICollection<CourseReview>? CourseReviews { get; set; }

        // Phản hồi, hỗ trợ, thành tích
        public ICollection<Feedback>? Feedbacks { get; set; }
        public ICollection<SupportTicket>? SupportTickets { get; set; }
        public ICollection<Achievement>? Achievements { get; set; }

        // Bảng xếp hạng, thử thách
        public ICollection<LeaderBoard>? LeaderBoards { get; set; }
        [InverseProperty("Challenger")]
        public ICollection<Challenge>? ChallengesAsChallenger { get; set; }

        [InverseProperty("Challenged")]
        public ICollection<Challenge>? ChallengesAsChallenged { get; set; }

        // Giải đấu, đối đầu
        public ICollection<TournamentParticipant>? TournamentParticipants { get; set; }
        [InverseProperty("Player1")]
        public ICollection<Pairing>? PairingsAsPlayer1 { get; set; }

        [InverseProperty("Player2")]
        public ICollection<Pairing>? PairingsAsPlayer2 { get; set; }

        // Đặt sân, gói định kỳ, điểm thưởng
        public ICollection<RecurringBookingPackage>? RecurringBookingPackages { get; set; }
        public ICollection<CourtBooking>? CourtBookings { get; set; }
        public ICollection<RewardPoint>? RewardPoints { get; set; }
    }

    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Expired,
        Locked
    }


    #endregion

    #region CourseClass entity
    public class CourseCategory
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }              // Ví dụ: Kỹ thuật, Thể lực, Dinh dưỡng
        public string? Description { get; set; }

        public ICollection<Course>? Courses { get; set; }
    }
    public class Course
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int DurationMonths { get; set; }

        public int CategoryId { get; set; }
        public CourseCategory Category { get; set; }
        public bool isActive { get; set; } = true;
        public string Level { get; set; }

        public string? ImageUrl { get; set; }

        public ICollection<Certificate>? Certificates { get; set; }
        public ICollection<CourseClass>? Classes { get; set; }
        public ICollection<CourseReview>? CourseReviews { get; set; }
    }
  
    public class CourseClass
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; }
        public Guid CoachId { get; set; }
        public ApplicationUser Coach { get; set; }
        public int Capacity { get; set; }
        public DateTime RegistrationStart { get; set; }
        public DateTime RegistrationEnd { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; }
        public int? SessionsPerWeek { get; set; }
        public string? TimeSlot { get; set; }
        public ICollection<ClassSchedule>? Schedules { get; set; }
        public ICollection<CourseRegistration>? Registrations { get; set; }
        public ICollection<RecurrencePattern> Patterns { get; set; } = new List<RecurrencePattern>();
    }

    #endregion

    #region CourseRegistration entity


    public class CourseRegistration
    {
        [Key]
        public int Id { get; set; }               // Khóa chính của bảng CourseRegistration

        // Học viên đăng ký (liên kết đến ApplicationUser)
        public Guid StudentId { get; set; }
        public ApplicationUser Student { get; set; }

        // Tham chiếu đến lớp học
        public int CourseClassId { get; set; }
        public CourseClass CourseClass { get; set; }

        // Thời điểm học viên đăng ký vào lớp
        public DateTime RegisteredAt { get; set; }

        // Thông tin thanh toán (nếu quản lý tại đây)
        public decimal? PaymentAmount { get; set; } // Số tiền đã thanh toán (có thể null nếu chưa thanh toán)
        public DateTime? PaymentDate { get; set; }  // Thời điểm thanh toán (có thể null)

        // Trạng thái đăng ký (ví dụ: "Pending", "Paid", "Approved", "Cancelled")
        public string Status { get; set; }         // Lưu trạng thái dưới dạng chuỗi
        public string? PayosOrderCode { get; set; }
        public string? PayosPaymentLink { get; set; }
    }
    #endregion

    #region Certificate entity
    public class Certificate
    {
        [Key]
        public int Id { get; set; }

        public Guid UserId { get; set; } // Học viên nhận chứng chỉ
        public ApplicationUser User { get; set; } // Navigation property

        public int CourseId { get; set; } // Khóa học đã hoàn thành
        public Course Course { get; set; } // Navigation property

        public int? CourseClassId { get; set; } // Nếu muốn nhớ lớp học cụ thể (tùy chọn)
        public CourseClass? CourseClass { get; set; } // Navigation property

        // >> THUỘC TÍNH MỚI CHO CHỨC NĂNG TẠO CHỨNG CHỈ <<
        [Required]
        [StringLength(200)]
        public string Title { get; set; } // Tiêu đề/Danh hiệu của chứng chỉ (ví dụ: "Chứng chỉ Hoàn thành", "Chứng chỉ Xuất sắc")

        [Required]
        [StringLength(50)]
        public string AcademicYear { get; set; } // Niên khóa hoặc thời gian hoàn thành (ví dụ: "2023-2024", "Khóa 1/2024")

        [StringLength(100)]
        public string? IssuedBy { get; set; } = "Trung Tâm Cầu Lông [Tên Trung Tâm]"; // Người/Tổ chức cấp chứng chỉ (có thể có giá trị mặc định)


        public DateTime IssuedDate { get; set; } // Ngày cấp chứng chỉ

        [Required]
        [StringLength(50)]
        public string CertificateCode { get; set; } // Mã chứng chỉ để tra cứu (ví dụ: auto-generated)

        public string? FileUrl { get; set; } // Link file chứng chỉ bản mềm (nếu có, sau khi tạo PDF/hình ảnh)

        [Required]
        [StringLength(50)]
        public string Status { get; set; } // Trạng thái chứng chỉ (ví dụ: "Issued", "Revoked", "Pending")
    }

    #endregion

    #region ClassSchedule, Attendance, LessonComment entities
    // RecurrencePattern.cs
    public class RecurrencePattern
    {
        [Key]
        public int Id { get; set; }

        // Khóa ngoại về lớp
        public int CourseClassId { get; set; }
        public CourseClass CourseClass { get; set; }

        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsSingleUse { get; set; } = false; 
    }

    // ClassSchedule.cs
    // In NETZONE_Shared/Models/ClassSchedule.cs

    public class ClassSchedule
    {
        [Key] public int Id { get; set; }

        public int CourseClassId { get; set; }
        public CourseClass CourseClass { get; set; }

        public DateTime ScheduleDate { get; set; }

        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public int? PatternId { get; set; } 
        public RecurrencePattern? Pattern { get; set; } 

        public Guid CoachId { get; set; }
        public ApplicationUser Coach { get; set; }

        public int CourtId { get; set; }
        public Court Court { get; set; }

        public int CourtBookingId { get; set; }
        public CourtBooking CourtBooking { get; set; }

        public ICollection<LessonComment>? LessonComments { get; set; }
        public ICollection<Attendance>? Attendances { get; set; }
    }
    public class Attendance
    {
        [Key]
        public int Id { get; set; }

        public int ClassScheduleId { get; set; }
        public ClassSchedule ClassSchedule { get; set; }

        public Guid StudentId { get; set; }
        public ApplicationUser Student { get; set; }

        public bool IsPresent { get; set; }
    }

    public class TeachingDocument
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } // Tên file hiển thị

        [StringLength(500)]
        public string? Description { get; set; } // Mô tả tài liệu

        [Required]
        public string FilePath { get; set; } // Đường dẫn lưu trên server

        [StringLength(100)]
        public string ContentType { get; set; } // Ví dụ: "application/pdf"

        public long FileSize { get; set; } // Kích thước file (bytes)

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        // Khóa ngoại đến lớp học
        public int CourseClassId { get; set; }
        public CourseClass CourseClass { get; set; }

        // Khóa ngoại đến người upload (Coach)
        public Guid UploaderId { get; set; }
        public ApplicationUser Uploader { get; set; }
    }

    public class LessonComment
    {
        [Key]
        public int Id { get; set; }               // Khóa chính của bảng LessonComment

        // Tham chiếu đến ClassSchedule
        public int ClassScheduleId { get; set; }
        public ClassSchedule ClassSchedule { get; set; }

        // Người viết nhận xét (liên kết đến ApplicationUser)
        public Guid AuthorId { get; set; }
        public ApplicationUser Author { get; set; }

        // Nội dung nhận xét và thời điểm tạo
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    #endregion

    #region Quản lý sân bãi, đặt sân
    // Bảng Court: thông tin sân cầu lông
    public class Local
    {
        [Key] // Sử dụng [Key] để Entity Framework nhận diện đây là khóa chính
        public int Id { get; set; }

        [Required] // Nên thêm Required để đảm bảo tên khu không bị trống
        public string Name { get; set; } // Đổi tên 'local' thành 'Name' để rõ nghĩa hơn

        public string? Description { get; set; } // Thêm mô tả cho khu (tùy chọn)
        public bool? IsActive { get; set; }

        // Quan hệ một-nhiều: Một khu có thể có nhiều ảnh
        public ICollection<LocalImage>? Images { get; set; }

    }
    public class LocalImage
    {
        [Key]
        public int Id { get; set; } // Khóa chính của bảng ảnh

        [Required]
        public string ImageUrl { get; set; } // Đường dẫn URL của ảnh

        public string? Caption { get; set; } // Chú thích cho ảnh (tùy chọn)

        // Khóa ngoại để liên kết đến bảng Local
        public int LocalId { get; set; }
        public Local Local { get; set; } // Navigation property
    }
    public class Court
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }   // Tên hoặc số sân
        public string Location { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; } = true; // khi tạo sân mới, mặc định sân đó sẽ ở trạng thái "đang hoạt động"
        public string? ImageUrl { get; set; }


    }


    // Bảng CourtBooking: đặt sân đơn lẻ
    public class CourtBooking
    {
        [Key]
        public int Id { get; set; }
        public int PayosOrderCode { get; set; }
        public int CourtId { get; set; }
        [ForeignKey("CourtId")]
        public Court Court { get; set; }

        public Guid? UserId { get; set; }
        [ForeignKey("UserId")]
        public ApplicationUser User { get; set; }

        // ← new nullable FK
        public int? CourseClassId { get; set; }
        [ForeignKey("CourseClassId")]
        public CourseClass? CourseClass { get; set; }

        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal OriginalPrice { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Price { get; set; }

        public DateTime BookingTime { get; set; } = DateTime.UtcNow;

        [Required]
        public BookingStatus Status { get; set; }

        // Payos fields...
        public string? PayosPaymentId { get; set; }
        public string? PayosPaymentLink { get; set; }
        public string? PayosOrderStatus { get; set; }
        public string? PayosTransactionId { get; set; }
        public DateTime? PayosPaidAt { get; set; }
        public string? PayosWebhookStatus { get; set; }

        // Recurring package...
        public int? RecurringPackageId { get; set; }
        public RecurringBookingPackage? RecurringPackage { get; set; }
    }


    // Bảng RecurringBookingPackage: gói đặt sân định kỳ (theo tuần/tháng)
    public class RecurringBookingPackage
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public string Name { get; set; }
        // Mô tả lịch định kỳ (ví dụ: Thứ 3 và Thứ 5 hàng tuần)
        public string ScheduleDescription { get; set; }
        public decimal Price { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public ICollection<CourtBooking>? Bookings { get; set; }
    }

    // Time Slot: khoảng thời gian đặt sân
    public class TimeSlot
    {
        [Key]
        public int Id { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Description { get; set; } // Ví dụ: "Giờ cao điểm", "Giờ thường"
        public decimal PriceModifier { get; set; } // Hệ số nhân giá, ví dụ: 1.2 cho giờ cao điểm
    }

    // Bảng Payment: quản lý thanh toán (đặt cọc, thanh toán)
    public class Payment
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaidAt { get; set; }
        public string PaymentMethod { get; set; } // (tiền mặt, thẻ, ví điện tử, v.v.)
        public string Description { get; set; }
        public int? CourtBookingId { get; set; } // Cho phép null vì có thể có các khoản thanh toán khác
        [ForeignKey("CourtBookingId")]
        public CourtBooking? CourtBooking { get; set; }
    }

    // Bảng Refund: quản lý hoàn tiền
    public class Refund
    {
        [Key]
        public int Id { get; set; }
        public int PaymentId { get; set; }
        public Payment Payment { get; set; }
        public decimal Amount { get; set; }
        public DateTime RefundedAt { get; set; }
        public string Reason { get; set; }
    }
    #endregion

    #region Thành viên, điểm thưởng, voucher, giao dịch
    public enum BenefitType
    {
        CourtDiscount,      // Giảm giá đặt sân
        CourseDiscount,     // Giảm giá khóa học
        FreeDrink,          // Tặng nước miễn phí
        FreeRacketRental    // Miễn phí thuê vợt
    }
    // Bảng MembershipPackage: các gói thành viên
    public class UserMembership
    {
        [Key]
        public int Id { get; set; }

        public Guid? UserId { get; set; }
        public ApplicationUser User { get; set; }

        public int MembershipPackageId { get; set; }
        public MembershipPackage MembershipPackage { get; set; }

        public DateTime PurchaseDate { get; set; }
        public DateTime ExpiryDate { get; set; }

        [NotMapped] // Thuộc tính này không được lưu vào database
        public bool IsActive => DateTime.UtcNow < ExpiryDate;
    }
    public class MembershipPackage
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        public string Description { get; set; }

        public decimal Price { get; set; }
        public bool IsActive { get; set; }


        // Thời hạn gói theo tháng
        public int DurationMonths { get; set; }

        // Điểm thưởng cộng thêm khi mua gói
        public int? BonusPoints { get; set; }

        // Danh sách người dùng mua gói này
        public ICollection<ApplicationUser>? Users { get; set; }

        // Danh sách quyền lợi gắn với gói
        public List<MembershipBenefit> Benefits { get; set; } = new List<MembershipBenefit>();
    }

    public class MembershipBenefit
    {
        public int Id { get; set; }
        public string Description { get; set; } // Mô tả vẫn là string, ví dụ: "Giảm 15% đặt sân"

        // THAY ĐỔI Ở ĐÂY
        public BenefitType Type { get; set; }   // Dùng enum để xác định loại quyền lợi

        public decimal? Value { get; set; } // Ví dụ: 0.15 cho giảm giá 15%

        public int MembershipPackageId { get; set; }
        public MembershipPackage MembershipPackage { get; set; }
    }


    // Bảng RewardPoint: lịch sử tích điểm của thành viên
    public class RewardPoint
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public int Points { get; set; }
        public DateTime EarnedAt { get; set; }
        public string Description { get; set; }
    }


    // Bảng TransactionHistory: lịch sử giao dịch (đặt sân, mua hàng, nạp tiền, v.v.)
    public class TransactionHistory
    {
        [Key]
        public int Id { get; set; }
        public Guid? UserId { get; set; }
        public ApplicationUser User { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string Type { get; set; }
        public string Description { get; set; }
        public string PaymentMethod { get; set; }

        public int PayosOrderCode { get; set; }


        public string? Status { get; set; }
        // THÊM CÁC TRƯỜNG KHÓA NGOẠI
        public int? CourtBookingId { get; set; }
        public CourtBooking? CourtBooking { get; set; }
        public int? CourseRegistrationId { get; set; }
        public CourseRegistration? CourseRegistration { get; set; }
        // Membership 
        public int? UserMembershipId { get; set; }
        public UserMembership? UserMembership { get; set; }
    }
    #endregion

    #region Thách đấu & Bảng xếp hạng
    // Bảng Challenge: thách đấu giữa hai học viên
    public class Challenge
    {
        [Key]
        public int Id { get; set; }
        public Guid ChallengerId { get; set; }
        public ApplicationUser Challenger { get; set; }
        public Guid ChallengedId { get; set; }
        public ApplicationUser Challenged { get; set; }
        public DateTime ChallengeDate { get; set; }
        public string Status { get; set; } // ví dụ: "Pending", "Accepted", "Completed"
                                           // Kết quả thách đấu
        public ChallengeResult Result { get; set; }
    }

    // Bảng ChallengeResult: kết quả của thách đấu
    public class ChallengeResult
    {
        [Key]
        public int Id { get; set; }
        public int ChallengeId { get; set; }
        public Challenge Challenge { get; set; }
        public int ScoreChallenger { get; set; }
        public int ScoreChallenged { get; set; }
        public Guid WinnerId { get; set; }
        public ApplicationUser Winner { get; set; }
    }

    // Bảng LeaderBoard: bảng xếp hạng người chơi
    public class LeaderBoard
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public int Rank { get; set; }
        public int Points { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
    #endregion

    #region Sự kiện, giải đấu
    // Bảng Tournament: thông tin giải đấu
    public class Tournament
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Type { get; set; } // ví dụ: "Single", "Double", ...
        public ICollection<TournamentParticipant>? Participants { get; set; }
    }

    // Bảng TournamentParticipant: người tham gia giải đấu
    public class TournamentParticipant
    {
        [Key]
        public int Id { get; set; }
        public int TournamentId { get; set; }
        public Tournament Tournament { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
    }

    // Bảng Pairing: phân cặp cho một trận đấu trong giải
    public class Pairing
    {
        [Key]
        public int Id { get; set; }
        public int TournamentId { get; set; }
        public Tournament Tournament { get; set; }
        public Guid Player1Id { get; set; }
        public ApplicationUser Player1 { get; set; }
        public Guid Player2Id { get; set; }
        public ApplicationUser Player2 { get; set; }
        public int Round { get; set; }
        public TournamentMatchResult MatchResult { get; set; }
    }

    // Bảng TournamentMatchResult: kết quả trận đấu trong giải
    public class TournamentMatchResult
    {
        [Key]
        public int Id { get; set; }
        public int PairingId { get; set; }
        public Pairing Pairing { get; set; }
        public int ScorePlayer1 { get; set; }
        public int ScorePlayer2 { get; set; }
        public Guid WinnerId { get; set; }
        public ApplicationUser Winner { get; set; }
    }
    #endregion

    #region Đánh giá, phản hồi, liên hệ hỗ trợ
    // Bảng CourseReview: đánh giá khóa học của học viên
    public class CourseReview
    {
        [Key]
        public int Id { get; set; }
        public Guid StudentId { get; set; }
        public ApplicationUser Student { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; }
        public int Rating { get; set; } // 1-5 sao
        public string Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Bảng Feedback: phản hồi chung từ người dùng
    public class Feedback
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Bảng SupportTicket: liên hệ, trợ giúp (vé hỗ trợ)
    public class SupportTicket
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public string Subject { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; }
        public ICollection<SupportResponse>? Responses { get; set; }
    }

    // Bảng SupportResponse: phản hồi cho vé hỗ trợ
    public class SupportResponse
    {
        [Key]
        public int Id { get; set; }
        public int TicketId { get; set; }
        public SupportTicket Ticket { get; set; }
        public Guid ResponderId { get; set; }
        public ApplicationUser Responder { get; set; }
        public string Message { get; set; }
        public DateTime RespondedAt { get; set; }
    }
    #endregion

    #region Thông báo, CRM, hệ thống hỗ trợ, chia sẻ thành tích
    // Bảng Notification: thông báo đến người dùng
    public class Notification
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }

        // Optional
        public Guid SentById { get; set; }
        public ApplicationUser SentBy { get; set; }

        public ICollection<UserNotification> UserNotifications { get; set; }
    }

    public class UserNotification
    {
        public int Id { get; set; }

        public int NotificationId { get; set; }
        public Notification Notification { get; set; }

        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }

        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
    }


    // Bảng Achievement: thành tích của người dùng
    public class Achievement
    {
        [Key]
        public int Id { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime AchievedAt { get; set; }
    }
    #endregion
}
