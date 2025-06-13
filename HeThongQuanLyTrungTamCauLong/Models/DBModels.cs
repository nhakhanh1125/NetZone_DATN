using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NETZONE_BackEnd.Models
{
    #region Quản lý tài khoản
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
        public string? Role { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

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


    #endregion

    #region Quản lý khóa học, lớp học
    // Bảng Course: thông tin khóa học (tên, mô tả, giá, thời gian học)
    public class Course
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        // Thời gian học (tháng)
        public int DurationMonths { get; set; }

        public ICollection<CourseClass>? Classes { get; set; }
        public ICollection<CourseReview>? CourseReviews { get; set; }
    }

    // Bảng CourseClass: các lớp học thuộc khóa học, có huấn luyện viên phụ trách
    public class CourseClass
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; }
        public Guid CoachId { get; set; }
        public ApplicationUser Coach { get; set; }
        // Sức chứa tối đa của lớp học
        public int Capacity { get; set; }

        public ICollection<ClassSchedule>? Schedules { get; set; }
        public ICollection<CourseRegistration>? Registrations { get; set; }
    }

    // Bảng CourseRegistration: học viên đăng ký tham gia khóa học/lớp học
    public class CourseRegistration
    {
        [Key]
        public int Id { get; set; }
        public Guid StudentId { get; set; }
        public ApplicationUser Student { get; set; }
        public int CourseClassId { get; set; }
        public CourseClass CourseClass { get; set; }
        public DateTime RegisteredAt { get; set; }
        // Trạng thái đăng ký (chờ, đã duyệt, hủy, v.v.)
        public string Status { get; set; }
    }
    // Bảng Certificate: chứng chỉ cấp cho học viên sau khi hoàn thành khóa học
    public class Certificate
    {
        [Key]
        public int Id { get; set; }

        // Người nhận chứng chỉ
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }

        // Lớp học đã hoàn thành (liên kết đến CourseClass hoặc Course tùy nhu cầu)
        public int CourseClassId { get; set; }
        public CourseClass CourseClass { get; set; }

        // Ngày cấp chứng chỉ
        public DateTime IssuedDate { get; set; }

        // Mã chứng chỉ (có thể dùng để kiểm tra/tra cứu)
        public string CertificateCode { get; set; }

        // File hoặc URL bản mềm (nếu cần)
        public string? FileUrl { get; set; }

        // Trạng thái chứng chỉ (ví dụ: "Đã cấp", "Thu hồi", v.v.)
        public string Status { get; set; }
    }

    #endregion

    #region Lịch học & Buổi học
    // Bảng ClassSchedule: lịch trình của từng buổi học (ngày, giờ, giảng viên)
    public class ClassSchedule
    {
        [Key]
        public int Id { get; set; }
        public int CourseClassId { get; set; }
        public CourseClass CourseClass { get; set; }
        public DateTime ScheduleDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        // Giảng viên phụ trách buổi học (mặc định là huấn luyện viên của lớp)
        public Guid TrainerId { get; set; }
        public ApplicationUser Trainer { get; set; }

        public ICollection<Attendance>? Attendances { get; set; }
        public ICollection<LessonComment>? LessonComments { get; set; }
    }

    // Bảng Attendance: điểm danh học viên cho mỗi buổi học
    public class Attendance
    {
        [Key]
        public int Id { get; set; }
        public int ClassScheduleId { get; set; }
        public ClassSchedule ClassSchedule { get; set; }
        public Guid StudentId { get; set; }
        public ApplicationUser Student { get; set; }
        // Có mặt hay vắng
        public bool IsPresent { get; set; }
    }

    // Bảng LessonComment: nhận xét của huấn luyện viên sau mỗi buổi học
    public class LessonComment
    {
        [Key]
        public int Id { get; set; }
        public int ClassScheduleId { get; set; }
        public ClassSchedule ClassSchedule { get; set; }
        public Guid AuthorId { get; set; }
        public ApplicationUser Author { get; set; }
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    #endregion

    #region Quản lý sân bãi, đặt sân
    // Bảng Court: thông tin sân cầu lông
    public class Court
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }   // Tên hoặc số sân
        public string Location { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; } = true; // khi tạo sân mới, mặc định sân đó sẽ ở trạng thái "đang hoạt động"

        
    }

    // Bảng CourtBooking: đặt sân đơn lẻ
    public class CourtBooking
    {
        [Key]
        public int Id { get; set; }
        public int CourtId { get; set; }
        public Court Court { get; set; }
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public decimal Price { get; set; }
        // Tham chiếu gói đặt sân định kỳ (nếu có)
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
    // Bảng MembershipPackage: các gói thành viên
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
        public ICollection<MembershipBenefit>? Benefits { get; set; }
    }

    public class MembershipBenefit
    {
        public int Id { get; set; }

        // Tên mô tả cho admin hoặc hiển thị
        public string Description { get; set; }

        // Loại quyền lợi (giảm giá, ưu tiên đặt sân, tặng giờ,...)
        public string Type { get; set; }

        // Giá trị đi kèm, ví dụ: 0.2 => giảm 20%
        public decimal? Value { get; set; }

        // Gắn với gói nào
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
        public Guid UserId { get; set; }
        public ApplicationUser User { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        // Loại giao dịch (ví dụ: "Booking", "Order", "Membership", ...)
        public string Type { get; set; }
        public string Description { get; set; }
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
