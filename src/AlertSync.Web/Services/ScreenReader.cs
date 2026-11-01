using System.Security.Claims;
using AlertSync.Web.Data;
using AlertSync.Web.Layout;
using AlertSync.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace AlertSync.Web.Services;

public class ScreenReader
{
    private readonly AlertSyncDbContext _db;
    private readonly IHttpContextAccessor _http;

    public ScreenReader(AlertSyncDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public string UserId =>
        _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<TimeZoneInfo> ZoneAsync()
    {
        var id = await _db.UserPreferences
            .AsNoTracking()
            .Where(preference => preference.UserId == UserId)
            .Select(preference => preference.TimeZone)
            .FirstOrDefaultAsync();
        return UserClock.Find(id);
    }

    public async Task<UserPreference?> PreferenceAsync() =>
        await _db.UserPreferences.AsNoTracking().FirstOrDefaultAsync(preference => preference.UserId == UserId);

    public async Task<List<string>> CategoryNamesAsync() =>
        await _db.Categories.AsNoTracking()
            .Where(category => category.UserId == UserId)
            .OrderBy(category => category.Name)
            .Select(category => category.Name)
            .ToListAsync();

    public async Task<List<CategorySample>> CategoriesAsync()
    {
        var rows = await _db.Categories.AsNoTracking()
            .Where(category => category.UserId == UserId)
            .OrderBy(category => category.Name)
            .Select(category => new
            {
                category.Name,
                category.Description,
                Count = category.Reminders.Count()
            })
            .ToListAsync();

        return rows.Select(row => new CategorySample
        {
            Name = row.Name,
            Description = row.Description ?? string.Empty,
            ReminderCount = row.Count
        }).ToList();
    }

    public async Task<List<ReminderSample>> RemindersAsync()
    {
        var zone = await ZoneAsync();
        var rows = await _db.Reminders.AsNoTracking()
            .Include(reminder => reminder.Category)
            .Where(reminder => reminder.UserId == UserId)
            .ToListAsync();
        return rows.Select(reminder => MapReminder(reminder, zone)).ToList();
    }

    public async Task<ReminderSample?> ReminderAsync(int id)
    {
        var zone = await ZoneAsync();
        var reminder = await _db.Reminders.AsNoTracking()
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        return reminder is null ? null : MapReminder(reminder, zone);
    }

    public async Task<List<FamilySample>> FamilyAsync()
    {
        var rows = await _db.FamilyMembers.AsNoTracking()
            .Where(member => member.UserId == UserId)
            .OrderBy(member => member.Name)
            .Select(member => new
            {
                member.Id,
                member.Name,
                member.Relationship,
                member.DateOfBirth,
                member.Notes,
                Count = member.Documents.Count()
            })
            .ToListAsync();
        return rows.Select(member => new FamilySample
        {
            Id = member.Id,
            Name = member.Name,
            Relationship = member.Relationship.ToString(),
            DateOfBirth = member.DateOfBirth,
            Notes = member.Notes ?? string.Empty,
            DocumentCount = member.Count
        }).ToList();
    }

    public async Task<FamilySample?> FamilyMemberAsync(int id) =>
        (await FamilyAsync()).FirstOrDefault(member => member.Id == id);

    public async Task<List<DocumentSample>> DocumentsAsync()
    {
        var zone = await ZoneAsync();
        var rows = await _db.UserDocuments.AsNoTracking()
            .Include(document => document.FamilyMember)
            .Where(document => document.UserId == UserId)
            .ToListAsync();
        return rows.Select(document => MapDocument(document, zone)).ToList();
    }

    public async Task<DocumentSample?> DocumentAsync(int id)
    {
        var zone = await ZoneAsync();
        var document = await _db.UserDocuments.AsNoTracking()
            .Include(item => item.FamilyMember)
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        return document is null ? null : MapDocument(document, zone);
    }

    public async Task<List<NotificationSample>> NotificationsAsync()
    {
        var zone = await ZoneAsync();
        var rows = await _db.UserNotifications.AsNoTracking()
            .Include(notification => notification.Reminder)
            .Where(notification => notification.UserId == UserId)
            .OrderByDescending(notification => notification.CreatedAt)
            .ToListAsync();
        return rows.Select(notification => new NotificationSample
        {
            Id = notification.Id,
            Message = notification.Message,
            ReminderId = notification.ReminderId,
            ReminderTitle = notification.Reminder.Title,
            IsRead = notification.IsRead,
            CreatedAt = UserClock.ToLocal(notification.CreatedAt, zone)
        }).ToList();
    }

    public async Task<int> UnreadCountAsync() =>
        await _db.UserNotifications.CountAsync(notification => notification.UserId == UserId && !notification.IsRead);

    public static ReminderSample MapReminder(Reminder reminder, TimeZoneInfo zone)
    {
        var dueUtc = reminder.DueAt.Kind == DateTimeKind.Utc
            ? reminder.DueAt
            : DateTime.SpecifyKind(reminder.DueAt, DateTimeKind.Utc);
        var localDue = UserClock.ToLocal(dueUtc, zone);
        return new ReminderSample
        {
            Id = reminder.Id,
            Title = reminder.Title,
            Description = reminder.Description ?? string.Empty,
            DueAt = localDue,
            Category = reminder.Category.Name,
            Priority = reminder.Priority.ToString(),
            LeadTime = DisplayLabels.LeadTime(reminder.LeadTime),
            Repeat = DisplayLabels.Repeat(reminder.IsRecurring, reminder.RecurrenceType),
            IsCompleted = reminder.IsCompleted,
            CreatedAt = UserClock.ToLocal(reminder.CreatedAt, zone),
            CompletedAt = reminder.CompletedAt is null ? null : UserClock.ToLocal(reminder.CompletedAt.Value, zone),
            StatusOverride = ReminderStatus.For(reminder.IsCompleted, dueUtc, DateTime.UtcNow)
        };
    }

    private static DocumentSample MapDocument(UserDocument document, TimeZoneInfo zone) => new()
    {
        Id = document.Id,
        Name = document.DocumentName,
        Type = DisplayLabels.DocumentTypeLabel(document.DocumentType),
        FamilyMember = document.FamilyMember?.Name,
        FileLabel = document.OriginalFileName,
        SizeLabel = UploadRules.SizeLabel(document.FileSize),
        UploadedAt = UserClock.ToLocal(document.UploadedAt, zone),
        Description = document.Description ?? string.Empty
    };
}
