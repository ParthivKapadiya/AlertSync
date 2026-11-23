using AlertSync.Web.Data;
using AlertSync.Web.Layout;
using AlertSync.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AlertSync.Web.Services;

public static class AccountSetup
{
    public static async Task SeedAsync(AlertSyncDbContext db, ApplicationUser user)
    {
        var now = DateTime.UtcNow;
        if (!await db.UserPreferences.AnyAsync(preference => preference.UserId == user.Id))
        {
            db.UserPreferences.Add(new UserPreference
            {
                UserId = user.Id,
                TimeZone = "Asia/Kolkata",
                InAppNotificationsEnabled = true,
                UpdatedAt = now
            });
        }

        if (!await db.Categories.AnyAsync(category => category.UserId == user.Id))
        {
            foreach (var name in LayoutSampleCatalog.CategoryNames)
            {
                db.Categories.Add(new Category
                {
                    UserId = user.Id,
                    Name = name,
                    Description = LayoutSampleCatalog.CategoryDescriptions[name],
                    CreatedAt = now
                });
            }
        }

        await db.SaveChangesAsync();
    }

    public static async Task EnsureDemoUserAsync(Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager, AlertSyncDbContext db)
    {
        const string demoEmail = "demo@alertsync.com";
        var demoUser = await userManager.FindByEmailAsync(demoEmail);
        if (demoUser is null)
        {
            demoUser = new ApplicationUser
            {
                UserName = demoEmail,
                Email = demoEmail,
                FullName = "Parthiv Kapadiya",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(demoUser, "Password123");
            if (!result.Succeeded)
            {
                return;
            }

            await SeedAsync(db, demoUser);

            var father = new FamilyMember
            {
                UserId = demoUser.Id,
                Name = "Harish Kapadiya",
                Relationship = RelationshipType.Father,
                DateOfBirth = new DateOnly(1972, 8, 15),
                Notes = "Primary family contact",
                CreatedAt = DateTime.UtcNow
            };
            db.FamilyMembers.Add(father);
            await db.SaveChangesAsync();

            var collegeCat = await db.Categories.FirstOrDefaultAsync(c => c.UserId == demoUser.Id && c.Name == "College");
            var projectCat = await db.Categories.FirstOrDefaultAsync(c => c.UserId == demoUser.Id && c.Name == "Project");

            var now = DateTime.UtcNow;
            if (projectCat is not null)
            {
                var reminder1 = new Reminder
                {
                    UserId = demoUser.Id,
                    CategoryId = projectCat.Id,
                    Title = "CE545 Final Submission and Viva",
                    Description = "AlertSync presentation and live code execution for final evaluation.",
                    DueAt = now.AddDays(2),
                    Priority = Priority.High,
                    LeadTime = ReminderLeadTime.OneDay,
                    IsRecurring = false,
                    IsCompleted = false,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                reminder1.Alerts.Add(new ReminderAlert
                {
                    NotifyAt = AlertSchedule.NotifyAt(reminder1.DueAt, reminder1.LeadTime)
                });
                db.Reminders.Add(reminder1);
            }

            if (collegeCat is not null)
            {
                var reminder2 = new Reminder
                {
                    UserId = demoUser.Id,
                    CategoryId = collegeCat.Id,
                    Title = "Semester Project Documentation Review",
                    Description = "Review architecture and design diagrams with team.",
                    DueAt = now.AddDays(-1),
                    Priority = Priority.Medium,
                    LeadTime = ReminderLeadTime.OneHour,
                    IsRecurring = false,
                    IsCompleted = true,
                    CompletedAt = now.AddHours(-6),
                    CreatedAt = now.AddDays(-3),
                    UpdatedAt = now
                };
                db.Reminders.Add(reminder2);
            }

            await db.SaveChangesAsync();
        }
        else
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(demoUser);
            await userManager.ResetPasswordAsync(demoUser, token, "Password123");
        }

        var vivaUser = await userManager.FindByEmailAsync("viva.alertsync@example.com");
        if (vivaUser is not null)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(vivaUser);
            await userManager.ResetPasswordAsync(vivaUser, token, "Password123");
        }
    }
}
