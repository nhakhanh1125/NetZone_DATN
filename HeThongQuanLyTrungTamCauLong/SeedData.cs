using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NETZONE_Shared.Models;

namespace NETZONE_BackEnd.Data
{
    public static class SeedData
    {
        public static async Task Initialize(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole<Guid>> roleManager)
        {
            // Apply migrations
            await context.Database.MigrateAsync();

            // 1. Seed Roles
            string[] roles = new[] { "Admin", "Coach", "Student", "Employee" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }

            // 2. Seed Users
            if (!userManager.Users.Any())
            {
                var admin = new ApplicationUser { Id = Guid.NewGuid(), UserName = "admin@netzone.com", Email = "admin@netzone.com", FullName = "System Administrator", CreatedAt = DateTime.UtcNow, IsActive = true };
                await userManager.CreateAsync(admin, "Admin@123");
                await userManager.AddToRoleAsync(admin, "Admin");

                var coach = new ApplicationUser { Id = Guid.NewGuid(), UserName = "coach@netzone.com", Email = "coach@netzone.com", FullName = "Coaching Master", CreatedAt = DateTime.UtcNow, IsActive = true };
                await userManager.CreateAsync(coach, "Coach@123");
                await userManager.AddToRoleAsync(coach, "Coach");

                var student = new ApplicationUser { Id = Guid.NewGuid(), UserName = "student@netzone.com", Email = "student@netzone.com", FullName = "John Student", CreatedAt = DateTime.UtcNow, IsActive = true , AvatarUrl = "/uploads/courses/images1_20250721133537.jpg" };
                await userManager.CreateAsync(student, "Student@123");
                await userManager.AddToRoleAsync(student, "Student");


                var employeeEmail = "employee@netzone.com";
                if (await userManager.FindByEmailAsync(employeeEmail) == null)
                {
                    var employee = new ApplicationUser
                    {
                        Id = Guid.NewGuid(),
                        UserName = employeeEmail,
                        Email = employeeEmail,
                        FullName = "Hung Employee",
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };
                    var result = await userManager.CreateAsync(employee, "Employee@123");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(employee, "Employee");
                    }
                }


            }

            // 3. Seed Course Categories
            if (!context.CourseCategory.Any())
            {
                context.CourseCategory.AddRange(
                    new CourseCategory { Name = "Technique", Description = "Badminton techniques" },
                    new CourseCategory { Name = "Fitness", Description = "Physical training" });
                await context.SaveChangesAsync();
            }

            // 4. Seed Courses
            if (!context.Courses.Any())
            {
                var tech = context.CourseCategory.First(c => c.Name == "Technique");
                context.Courses.AddRange(
                    new Course { Name = "Badminton Basics", Description = "Introduction to badminton", Price = 50m, DurationMonths = 1, Level = "Beginner", CategoryId = tech.Id, ImageUrl = "https://localhost:7168/uploads/courses/download.jpg" },
                    new Course { Name = "Advanced Smashes", Description = "Smash techniques and power", Price = 80m, DurationMonths = 2, Level = "Advanced", CategoryId = tech.Id , ImageUrl = "https://localhost:7168/uploads/courses/images1_20250721133537.jpg" });
                await context.SaveChangesAsync();
            }

            // 5. Seed Course Classes
            if (!context.CourseClasses.Any())
            {
                var coach = userManager.Users.First(u => u.UserName == "coach@netzone.com");
                var basic = context.Courses.First(c => c.Name == "Badminton Basics");
                var adv = context.Courses.First(c => c.Name == "Advanced Smashes");

                context.CourseClasses.AddRange(
                    new CourseClass
                    {
                        Name = "Morning Basics",
                        CourseId = basic.Id,
                        CoachId = coach.Id,
                        Capacity = 10,
                        RegistrationStart = DateTime.UtcNow.AddDays(-7),
                        RegistrationEnd = DateTime.UtcNow.AddDays(7),
                        StartDate = DateTime.UtcNow.AddDays(10),
                        EndDate = DateTime.UtcNow.AddDays(40),
                        Status = "Scheduled",
                        SessionsPerWeek = 3,
                        TimeSlot = "Thứ 4,6 - 18:00-20:00; Thứ 3 - 14:00-16:00"
                    },
                    new CourseClass
                    {
                        Name = "Evening Smashes",
                        CourseId = adv.Id,
                        CoachId = coach.Id,
                        Capacity = 8,
                        RegistrationStart = DateTime.UtcNow.AddDays(-3),
                        RegistrationEnd = DateTime.UtcNow.AddDays(10),
                        StartDate = DateTime.UtcNow.AddDays(15),
                        EndDate = DateTime.UtcNow.AddDays(75),
                        Status = "Scheduled",
                        SessionsPerWeek = 2,
                        TimeSlot = "Thứ 4,6 - 18:00-20:00"
                    }
                );
                await context.SaveChangesAsync();
            }


            //// 6. Seed Course Registrations
            //if (!context.CourseRegistrations.Any())
            //{
            //    var student = userManager.Users.First(u => u.UserName == "student@netzone.com");
            //    var cls = context.CourseClasses.First();
            //    context.CourseRegistrations.Add(new CourseRegistration { StudentId = student.Id, CourseClassId = cls.Id, RegisteredAt = DateTime.UtcNow, Status = "Approved" });
            //    await context.SaveChangesAsync();
            //}

            // 7. Seed Payments & Refunds
            if (!context.Payments.Any())
            {
                var student = userManager.Users.First();
                var pay = new Payment { UserId = student.Id, Amount = 100m, PaidAt = DateTime.UtcNow, PaymentMethod = "Credit Card", Description = "Course fee" };
                context.Payments.Add(pay);
                await context.SaveChangesAsync();

                context.Refunds.Add(new Refund { PaymentId = pay.Id, Amount = 20m, RefundedAt = DateTime.UtcNow, Reason = "Refund demo" });
                await context.SaveChangesAsync();
            }

            // 8. Seed Courts & Bookings
            if (!context.Courts.Any())
            {
                var court = new Court { Name = "Court A", Location = "Hall 1", Price = 10m };
                context.Courts.Add(court);
                await context.SaveChangesAsync();

                var student = userManager.Users.First();
                context.CourtBookings.Add(new CourtBooking { CourtId = court.Id, UserId = student.Id, BookingDate = DateTime.UtcNow.Date, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(10, 0, 0), Price = 10m });
                await context.SaveChangesAsync();
            }

            // 9. Seed Recurring Packages
            if (!context.RecurringBookingPackages.Any())
            {
                var student = userManager.Users.First();
                context.RecurringBookingPackages.Add(new RecurringBookingPackage { UserId = student.Id, Name = "Weekly Pack", ScheduleDescription = "Every Monday", Price = 100m, StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddMonths(1) });
                await context.SaveChangesAsync();
            }

            // 10. Seed Membership & Rewards
            if (!context.MembershipPackages.Any())
            {
                var package = new MembershipPackage { Name = "Gold", Description = "Gold benefits", Price = 200m, DurationMonths = 6, BonusPoints = 50 };
                context.MembershipPackages.Add(package);
                await context.SaveChangesAsync();
                context.MembershipBenefits.Add(new MembershipBenefit
                {
                    MembershipPackageId = package.Id,
                    Description = "10% discount",
                    Type = BenefitType.CourtDiscount, 
                    Value = 0.1m
                });
                await context.SaveChangesAsync();
            }
            if (!context.RewardPoints.Any())
            {
                var student = userManager.Users.First();
                context.RewardPoints.Add(new RewardPoint { UserId = student.Id, Points = 100, EarnedAt = DateTime.UtcNow, Description = "Welcome bonus" });
                await context.SaveChangesAsync();
            }

            // 11. Seed Transactions
            if (!context.TransactionHistories.Any())
            {
                var student = userManager.Users.First();
                context.TransactionHistories.Add(new TransactionHistory { UserId = student.Id, TransactionDate = DateTime.UtcNow, Amount = 150m, Type = "Booking", Description = "Court booking" });
                await context.SaveChangesAsync();
            }

            // 12. Seed Notifications
            if (!context.Notifications.Any())
            {
                var admin = userManager.Users.First(u => u.UserName == "admin@netzone.com");
                var notif = new Notification { Title = "Welcome", Message = "Welcome to NETZONE!", CreatedAt = DateTime.UtcNow, SentById = admin.Id };
                context.Notifications.Add(notif);
                await context.SaveChangesAsync();
                var student = userManager.Users.First(u => u.UserName == "student@netzone.com");
                context.UserNotifications.Add(new UserNotification { NotificationId = notif.Id, UserId = student.Id, IsRead = false });
                await context.SaveChangesAsync();
            }

            // 13. Seed Feedback & Support
            if (!context.Feedbacks.Any())
            {
                var student = userManager.Users.First();
                context.Feedbacks.Add(new Feedback { UserId = student.Id, Subject = "Test feedback", Message = "Great platform!", CreatedAt = DateTime.UtcNow });
                await context.SaveChangesAsync();
            }
            if (!context.SupportTickets.Any())
            {
                var student = userManager.Users.First();
                var ticket = new SupportTicket { UserId = student.Id, Subject = "Help", Description = "Need assistance", CreatedAt = DateTime.UtcNow, Status = "Open" };
                context.SupportTickets.Add(ticket);
                await context.SaveChangesAsync();
                context.SupportResponses.Add(new SupportResponse { TicketId = ticket.Id, ResponderId = userManager.Users.First(u => u.UserName == "admin@netzone.com").Id, Message = "We are on it.", RespondedAt = DateTime.UtcNow });
                await context.SaveChangesAsync();
            }

            // 14. Seed Achievements
            if (!context.Achievements.Any())
            {
                var student = userManager.Users.First();
                context.Achievements.Add(new Achievement { UserId = student.Id, Title = "First Login", Description = "Logged in first time", AchievedAt = DateTime.UtcNow });
                await context.SaveChangesAsync();
            }

            // 15. Seed Course Reviews
            if (!context.CourseReviews.Any())
            {
                var student = userManager.Users.First();
                var course = context.Courses.First();
                context.CourseReviews.Add(new CourseReview { StudentId = student.Id, CourseId = course.Id, Rating = 5, Comment = "Excellent!", CreatedAt = DateTime.UtcNow });
                await context.SaveChangesAsync();
            }

            // 16. Seed Challenges & Results
            if (!context.Challenges.Any())
            {
                var student = userManager.Users.First();
                var coach = userManager.Users.First(u => u.UserName == "coach@netzone.com");
                var chal = new Challenge { ChallengerId = student.Id, ChallengedId = coach.Id, ChallengeDate = DateTime.UtcNow, Status = "Pending" };
                context.Challenges.Add(chal);
                await context.SaveChangesAsync();
                context.ChallengeResults.Add(new ChallengeResult { ChallengeId = chal.Id, ScoreChallenger = 21, ScoreChallenged = 15, WinnerId = student.Id });
                await context.SaveChangesAsync();
            }

            // 17. Seed LeaderBoard
            if (!context.LeaderBoards.Any())
            {
                var student = userManager.Users.First();
                context.LeaderBoards.Add(new LeaderBoard { UserId = student.Id, Rank = 1, Points = 100, UpdatedAt = DateTime.UtcNow });
                await context.SaveChangesAsync();
            }

            // 18. Seed Tournaments & Pairings
            if (!context.Tournaments.Any())
            {
                var tour = new Tournament { Name = "Summer Cup", StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddDays(7), Type = "Single" };
                context.Tournaments.Add(tour);
                await context.SaveChangesAsync();

                var student = userManager.Users.First();
                context.TournamentParticipants.Add(new TournamentParticipant { TournamentId = tour.Id, UserId = student.Id });
                await context.SaveChangesAsync();

                var coach = userManager.Users.First(u => u.UserName == "coach@netzone.com");
                var pairing = new Pairing { TournamentId = tour.Id, Player1Id = student.Id, Player2Id = coach.Id, Round = 1, MatchResult = new TournamentMatchResult { ScorePlayer1 = 21, ScorePlayer2 = 18, WinnerId = student.Id } };
                context.Pairings.Add(pairing);
                await context.SaveChangesAsync();
            }

            // Done seeding all modules
        }
    }
}
