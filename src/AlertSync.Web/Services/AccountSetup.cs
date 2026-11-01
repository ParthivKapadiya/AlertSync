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
}
