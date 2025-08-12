using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NETZONE_Shared.Models;
using System;
using System.Reflection.Emit;

namespace NETZONE_BackEnd.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<LocalImage> LocalImages { get; set; }
        public DbSet<Local> Locals { get; set; }
        public DbSet<RecurrencePattern> RecurrencePatterns { get; set; }
        public DbSet<CourseCategory> CourseCategory { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseClass> CourseClasses { get; set; }
        public DbSet<CourseRegistration> CourseRegistrations { get; set; }
        public DbSet<Certificate> Certificates { get; set; }
        public DbSet<ClassSchedule> ClassSchedules { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<TeachingDocument> TeachingDocuments { get; set; }
        public DbSet<LessonComment> LessonComments { get; set; }
        public DbSet<Court> Courts { get; set; }
        public DbSet<CourtBooking> CourtBookings { get; set; }

        public DbSet<RecurringBookingPackage> RecurringBookingPackages { get; set; }

        public DbSet<Payment> Payments { get; set; }
        public DbSet<Refund> Refunds { get; set; }

        public DbSet<MembershipPackage> MembershipPackages { get; set; }
        public DbSet<UserMembership> UserMemberships { get; set; }
        public DbSet<MembershipBenefit> MembershipBenefits { get; set; }
        public DbSet<RewardPoint> RewardPoints { get; set; }
        public DbSet<TransactionHistory> TransactionHistories { get; set; }

        public DbSet<Challenge> Challenges { get; set; }
        public DbSet<ChallengeResult> ChallengeResults { get; set; }
        public DbSet<LeaderBoard> LeaderBoards { get; set; }

        public DbSet<Tournament> Tournaments { get; set; }
        public DbSet<TournamentParticipant> TournamentParticipants { get; set; }
        public DbSet<Pairing> Pairings { get; set; }
        public DbSet<TournamentMatchResult> TournamentMatchResults { get; set; }

        public DbSet<CourseReview> CourseReviews { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<SupportResponse> SupportResponses { get; set; }

        public DbSet<Notification> Notifications { get; set; }
        public DbSet<UserNotification> UserNotifications { get; set; }
        public DbSet<Achievement> Achievements { get; set; }


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Identity table names
            builder.Entity<ApplicationUser>().ToTable("AspNetUsers");
            builder.Entity<IdentityRole<Guid>>().ToTable("AspNetRoles");

            // Certificate relationships
            builder.Entity<Certificate>()
                .HasOne(c => c.Course)
                .WithMany(cu => cu.Certificates)
                .HasForeignKey(c => c.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Certificate>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Certificate>()
                .HasOne(c => c.CourseClass)
                .WithMany()
                .HasForeignKey(c => c.CourseClassId)
                .OnDelete(DeleteBehavior.Restrict);

            // Attendance
            builder.Entity<Attendance>()
                .HasOne(a => a.ClassSchedule)
                .WithMany(cs => cs.Attendances)
                .HasForeignKey(a => a.ClassScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            // ClassSchedule
            builder.Entity<ClassSchedule>()
                .HasOne(cs => cs.CourseClass)
                .WithMany(cc => cc.Schedules)
                .HasForeignKey(cs => cs.CourseClassId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ClassSchedule>()
                .HasOne(cs => cs.Coach)
                .WithMany()
                .HasForeignKey(cs => cs.CoachId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LessonComment>()
            .HasOne(lc => lc.ClassSchedule)
            .WithMany() // Giả định ClassSchedule không có ICollection<LessonComment>
            .HasForeignKey(lc => lc.ClassScheduleId)
            .OnDelete(DeleteBehavior.Restrict); // hoặc .NoAction

            // CourseRegistration
            builder.Entity<CourseRegistration>()
                .HasOne(cr => cr.Student)
                .WithMany(u => u.CourseRegistrations)
                .HasForeignKey(cr => cr.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<CourseRegistration>()
                .HasOne(cr => cr.CourseClass)
                .WithMany(cc => cc.Registrations)
                .HasForeignKey(cr => cr.CourseClassId)
                .OnDelete(DeleteBehavior.Restrict);

            // Challenge
            builder.Entity<Challenge>()
                .HasOne(c => c.Challenger)
                .WithMany(u => u.ChallengesAsChallenger)
                .HasForeignKey(c => c.ChallengerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Challenge>()
                .HasOne(c => c.Challenged)
                .WithMany(u => u.ChallengesAsChallenged)
                .HasForeignKey(c => c.ChallengedId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Challenge>()
                .HasOne(c => c.Result)
                .WithOne(r => r.Challenge)
                .HasForeignKey<ChallengeResult>(r => r.ChallengeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Pairing
            builder.Entity<Pairing>()
                .HasOne(p => p.Player1)
                .WithMany(u => u.PairingsAsPlayer1)
                .HasForeignKey(p => p.Player1Id)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pairing>()
                .HasOne(p => p.Player2)
                .WithMany(u => u.PairingsAsPlayer2)
                .HasForeignKey(p => p.Player2Id)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pairing>()
                .HasOne(p => p.MatchResult)
                .WithOne(m => m.Pairing)
                .HasForeignKey<TournamentMatchResult>(m => m.PairingId)
                .OnDelete(DeleteBehavior.Cascade);

            // UserNotification
            builder.Entity<UserNotification>()
                .HasKey(un => un.Id);

            builder.Entity<UserNotification>()
                .HasOne(un => un.Notification)
                .WithMany()
                .HasForeignKey(un => un.NotificationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<UserNotification>()
                .HasOne(un => un.User)
                .WithMany()
                .HasForeignKey(un => un.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // SupportResponse
            builder.Entity<SupportResponse>()
                .HasOne(sr => sr.Ticket)
                .WithMany(st => st.Responses)
                .HasForeignKey(sr => sr.TicketId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SupportResponse>()
                .HasOne(sr => sr.Responder)
                .WithMany()
                .HasForeignKey(sr => sr.ResponderId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ClassSchedule>()
                .HasOne(cs => cs.Court)
                .WithMany()
                .HasForeignKey(cs => cs.CourtId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ClassSchedule>()
                .HasOne(cs => cs.Pattern)
                .WithMany()
                .HasForeignKey(cs => cs.PatternId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TeachingDocument>()
                .HasOne(td => td.CourseClass)
                .WithMany() // Giả định CourseClass không có ICollection<TeachingDocument>
                .HasForeignKey(td => td.CourseClassId)
                .OnDelete(DeleteBehavior.Restrict);
    
            builder.Entity<LessonComment>()
                .HasOne(lc => lc.ClassSchedule)
                .WithMany(cs => cs.LessonComments)
                .HasForeignKey(lc => lc.ClassScheduleId)
                .OnDelete(DeleteBehavior.NoAction);

        }
    }
}
