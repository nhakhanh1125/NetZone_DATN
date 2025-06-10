using System;
using System.Linq;
using System.Threading.Tasks; // Required for async operations
using NETZONE_BackEnd.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity; 

namespace NETZONE_BackEnd.Data
{
    public static class SeedData
    {
        public static async Task Initialize(ApplicationDbContext context, RoleManager<IdentityRole<Guid>> roleManager)
        {
            context.Database.Migrate();

            // Seed ApplicationUsers
            if (!context.Users.Any())
            {
                var user1 = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = "alice@example.com",
                    Email = "alice@example.com",
                    FullName = "Alice Nguyen",
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };
                var user2 = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = "bob@example.com",
                    Email = "bob@example.com",
                    FullName = "Bob Tran",
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };
                context.Users.AddRange(user1, user2);
                context.SaveChanges();
            }
            // --- Role Seeding ---
            // Define the roles to seed
            string[] roleNames = { "Student", "Admin", "Employee", "Coach" };

            foreach (var roleName in roleNames)
            {
                // Check if the role exists asynchronously
                var roleExists = await roleManager.RoleExistsAsync(roleName);
                if (!roleExists)
                {
                    // If the role doesn't exist, create it
                    var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                    if (result.Succeeded)
                    {
                        Console.WriteLine($"Role '{roleName}' created successfully.");
                    }
                    else
                    {
                        Console.WriteLine($"Error creating role '{roleName}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
                    }
                }
                else
                {
                    Console.WriteLine($"Role '{roleName}' already exists.");
                }
            }
            // --- End Role Seeding ---
            // Seed Courses
            if (!context.Courses.Any())
            {
                var course1 = new Course { Name = "Badminton Basics", Price = 50m, DurationMonths = 1 };
                var course2 = new Course {  Name = "Advanced Smashes", Price = 80m, DurationMonths = 2 };
                context.Courses.AddRange(course1, course2);
                context.SaveChanges();
            }

            // Seed CourseClasses
            if (!context.CourseClasses.Any())
            {
                var coach = context.Users.First();
                var cls1 = new CourseClass {  Name = "Morning Basic", CourseId = 1, CoachId = coach.Id, Capacity = 10 };
                var cls2 = new CourseClass {  Name = "Evening Smash", CourseId = 2, CoachId = coach.Id, Capacity = 8 };
                context.CourseClasses.AddRange(cls1, cls2);
                context.SaveChanges();
            }

            // Seed CourseRegistrations
            if (!context.CourseRegistrations.Any())
            {
                var student = context.Users.Skip(1).First();
                var reg = new CourseRegistration { StudentId = student.Id, CourseClassId = 1, RegisteredAt = DateTime.UtcNow, Status = "Approved" };
                context.CourseRegistrations.Add(reg);
                context.SaveChanges();
            }

            // Seed Certificates
            if (!context.Certificates.Any())
            {
                var user = context.Users.First();
                context.Certificates.Add(new Certificate
                {
                   
                    UserId = user.Id,
                    CourseClassId = 1,
                    IssuedDate = DateTime.UtcNow,
                    CertificateCode = "CERT-001",
                    Status = "Issued"
                });
                context.SaveChanges();
            }

            // ClassSchedule
            if (!context.ClassSchedules.Any())
            {
                context.ClassSchedules.AddRange(
                    new ClassSchedule
                    {
                      
                        CourseClassId = 1,
                        ScheduleDate = DateTime.UtcNow.Date.AddDays(1),
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(10, 30, 0),
                        TrainerId = context.Users.First().Id
                    },
                    new ClassSchedule
                    {
                     
                        CourseClassId = 2,
                        ScheduleDate = DateTime.UtcNow.Date.AddDays(2),
                        StartTime = new TimeSpan(18, 0, 0),
                        EndTime = new TimeSpan(19, 30, 0),
                        TrainerId = context.Users.First().Id
                    }
                );
                context.SaveChanges();
            }

            // Attendance
            if (!context.Attendances.Any())
            {
                var schedule1 = context.ClassSchedules.Find(1);
                var student = context.Users.Skip(1).First();
                context.Attendances.AddRange(
                    new Attendance {  ClassScheduleId = schedule1.Id, StudentId = student.Id, IsPresent = true },
                    new Attendance {  ClassScheduleId = schedule1.Id, StudentId = context.Users.First().Id, IsPresent = false }
                );
                context.SaveChanges();
            }

            // LessonComment
            if (!context.LessonComments.Any())
            {
                var schedule2 = context.ClassSchedules.Find(2);
                context.LessonComments.AddRange(
                    new LessonComment
                    {
                        
                        ClassScheduleId = schedule2.Id,
                        AuthorId = context.Users.First().Id,
                        Content = "Trainee showed great progress today.",
                        CreatedAt = DateTime.UtcNow
                    },
                    new LessonComment
                    {
                    
                        ClassScheduleId = schedule2.Id,
                        AuthorId = context.Users.First().Id,
                        Content = "Needs to improve footwork.",
                        CreatedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }
        

            // Seed Court
            if (!context.Courts.Any())
            {
                context.Courts.Add(new Court { Name = "Court A", Location = "Zone 1" });
                context.SaveChanges();
            }

            // CourtBooking
            if (!context.CourtBookings.Any())
            {
                context.CourtBookings.AddRange(
                    new CourtBooking
                    {
                       
                        CourtId = 1,
                        UserId = context.Users.First().Id,
                        BookingDate = DateTime.UtcNow.Date.AddDays(3),
                        StartTime = new TimeSpan(14, 0, 0),
                        EndTime = new TimeSpan(16, 0, 0),
                        Price = 30m
                    },
                    new CourtBooking
                    {
                        
                        CourtId = 1,
                        UserId = context.Users.Skip(1).First().Id,
                        BookingDate = DateTime.UtcNow.Date.AddDays(4),
                        StartTime = new TimeSpan(10, 0, 0),
                        EndTime = new TimeSpan(11, 30, 0),
                        Price = 20m,
                        RecurringPackageId = null
                    }
                );
                context.SaveChanges();
            }

            // Seed RecurringBookingPackage
            if (!context.RecurringBookingPackages.Any())
            {
                context.RecurringBookingPackages.Add(new RecurringBookingPackage
                {
                   
                    Name = "Weekly Court Package",
                    UserId = context.Users.First().Id,
                    StartDate = DateTime.UtcNow.Date,
                    EndDate = DateTime.UtcNow.AddMonths(1).Date,
                    ScheduleDescription = "Every Monday 7-9 AM"
                });
                context.SaveChanges();
            }

            // Seed Payment
            if (!context.Payments.Any())
            {
                context.Payments.Add(new Payment
                {
               
                    UserId = context.Users.First().Id,
                    Amount = 100,
                    PaidAt = DateTime.UtcNow,
                    Description = "thanh toan qua zalopay",
                    PaymentMethod ="Zalopay"

                });
                context.SaveChanges();
            }

            // Seed Refund
            if (!context.Refunds.Any())
            {
                context.Refunds.Add(new Refund
                {
                   
                    PaymentId = 1,
                    Amount = 20,
                    RefundedAt = DateTime.UtcNow,
                    Reason = "test"
                });
                context.SaveChanges();
            }

            // Seed MembershipPackage
            if (!context.MembershipPackages.Any())
            {
                context.MembershipPackages.Add(new MembershipPackage
                {
                   
                    Name = "Gold Membership",
                    Price = 200,
                    Description = "Benefits of Gold Members"
                });
                context.SaveChanges();
            }

            // MembershipBenefit
            if (!context.MembershipBenefits.Any())
            {
                context.MembershipBenefits.AddRange(
                    new MembershipBenefit
                    {
                       
                        MembershipPackageId = 1,
                        Description = "10% discount on court booking",
                        Type = "Discount",
                        Value = 0.10m
                    },
                    new MembershipBenefit
                    {
                      
                        MembershipPackageId = 1,
                        Description = "Priority access to new classes",
                        Type = "Access",
                        Value = null
                    }
                );
                context.SaveChanges();
            }
            // Seed RewardPoint
            if (!context.RewardPoints.Any())
            {
                context.RewardPoints.Add(new RewardPoint
                {
                    UserId = context.Users.First().Id,
                    Points = 100,
                    Description ="win"
                });
                context.SaveChanges();
            }

            // TransactionHistory
            if (!context.TransactionHistories.Any())
            {
                var user = context.Users.First();
                context.TransactionHistories.AddRange(
                    new TransactionHistory
                    {
                       
                        UserId = user.Id,
                        TransactionDate = DateTime.UtcNow.AddDays(-1),
                        Amount = 50m,
                        Type = "Course",
                        Description = "Payment for Badminton Basics course"
                    },
                    new TransactionHistory
                    {
                        
                        UserId = user.Id,
                        TransactionDate = DateTime.UtcNow,
                        Amount = 20m,
                        Type = "Refund",
                        Description = "Refund for session cancellation"
                    }
                );
                context.SaveChanges();
            }

            // Challenge
            if (!context.Challenges.Any())
            {
                var user1 = context.Users.First();
                var user2 = context.Users.Skip(1).First();
                context.Challenges.Add(
                    new Challenge
                    {
                      
                        ChallengerId = user1.Id,
                        ChallengedId = user2.Id,
                        ChallengeDate = DateTime.UtcNow.Date,
                        Status = "Pending"
                    }
                );
                context.SaveChanges();
            }

            // ChallengeResult
            if (!context.ChallengeResults.Any())
            {
                context.ChallengeResults.Add(
                    new ChallengeResult
                    {

                    ChallengeId = 1 ,
                        ScoreChallenger = 21,
                        ScoreChallenged = 18,
                        WinnerId = context.Challenges.Find(1).ChallengerId
                    }
                );
                context.SaveChanges();
            
        }

            // LeaderBoard
            if (!context.LeaderBoards.Any())
            {
                var user = context.Users.First();
                context.LeaderBoards.Add(
                    new LeaderBoard
                    {
                        UserId = user.Id,
                        Rank = 1,
                        Points = 300,
                        UpdatedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }

            // Tournament and related entities
            if (!context.Tournaments.Any())
            {
                context.Tournaments.Add(
                    new Tournament
                    {
                        Name = "Summer Cup",
                        StartDate = DateTime.UtcNow,
                        EndDate = DateTime.UtcNow.AddDays(2),
                        Type = "Single"
                    }
                );
                context.SaveChanges();
            }

            if (!context.TournamentParticipants.Any())
            {
                var tournament = context.Tournaments.Find(1);
                var user1 = context.Users.First();
                var user2 = context.Users.Skip(1).First();
                context.TournamentParticipants.AddRange(
                    new TournamentParticipant
                    {
                
                        TournamentId = tournament.Id,
                        UserId = user1.Id
                    },
                    new TournamentParticipant
                    {
                    
                        TournamentId = tournament.Id,
                        UserId = user2.Id
                    }
                );
                context.SaveChanges();
            }

            if (!context.Pairings.Any())
            {
                context.Pairings.Add(
                    new Pairing
                    {
                     
                        TournamentId = 1,
                        Player1Id = context.Users.First().Id,
                        Player2Id = context.Users.Skip(1).First().Id,
                        Round = 1
                    }
                );
                context.SaveChanges();
            }

        

            // TournamentMatchResult
            if (!context.TournamentMatchResults.Any())
            {
                context.TournamentMatchResults.Add(
                    new TournamentMatchResult
                    {
                       
                        PairingId = 1,
                        ScorePlayer1 = 15,
                        ScorePlayer2 = 21,
                        WinnerId = context.Pairings.Find(1).Player2Id
                    }
                );
                context.SaveChanges();
            }

            // CourseReview
            if (!context.CourseReviews.Any())
            {
                context.CourseReviews.AddRange(
                    new CourseReview
                    {
                        
                        StudentId = context.Users.First().Id,
                        CourseId = 1,
                        Rating = 4,
                        Comment = "Very informative",
                        CreatedAt = DateTime.UtcNow
                    },
                    new CourseReview
                    {
                      
                        StudentId = context.Users.Skip(1).First().Id,
                        CourseId = 2,
                        Rating = 5,
                        Comment = "Loved the coaching style",
                        CreatedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }

            // Feedback
            if (!context.Feedbacks.Any())
            {
                context.Feedbacks.Add(
                    new Feedback
                    {
                        UserId = context.Users.First().Id,
                        Subject = "General feedback",
                        Message = "Great experience!",
                        CreatedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }

            // SupportTicket and SupportResponse
            if (!context.SupportTickets.Any())
            {
                context.SupportTickets.Add(
                    new SupportTicket
                    {
                        
                        UserId = context.Users.First().Id,
                        Subject = "Login issue",
                        Description = "Can't login with my email.",
                        CreatedAt = DateTime.UtcNow,
                        Status = "Open"
                    }
                );
                context.SaveChanges();
            }

            if (!context.SupportResponses.Any())
            {
                context.SupportResponses.Add(
                    new SupportResponse
                    {
                        
                        TicketId = 1,
                        ResponderId = context.Users.Skip(1).First().Id,
                        Message = "Please reset your password.",
                        RespondedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }

            // Notification and UserNotification
            if (!context.Notifications.Any())
            {
                context.Notifications.Add(
                    new Notification
                    {
                      
                        Title = "New Course Available",
                        Message = "Enroll in our new Advanced Smashes course!",
                        CreatedAt = DateTime.UtcNow,
                        SentById = context.Users.First().Id
                    }
                );
                context.SaveChanges();
            }

            if (!context.UserNotifications.Any())
            {
                context.UserNotifications.Add(
                    new UserNotification
                    {
                    
                        NotificationId = 1,
                        UserId = context.Users.First().Id,
                        IsRead = false,
                        ReadAt = null
                    }
                );
                context.SaveChanges();
            }

            // Achievement
            if (!context.Achievements.Any())
            {
                context.Achievements.Add(
                    new Achievement
                    {
                    
                        UserId = context.Users.First().Id,
                        Title = "First Course Completed",
                        Description = "Completed your first course.",
                        AchievedAt = DateTime.UtcNow
                    }
                );
                context.SaveChanges();
            }
        }
    }
}
