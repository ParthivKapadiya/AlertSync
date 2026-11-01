using System.Security.Claims;
using AlertSync.Web.Data;
using AlertSync.Web.Models;
using AlertSync.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AlertSync.Web.Services;

public class UserRecords
{
    private readonly AlertSyncDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly DocumentStore _files;

    public UserRecords(AlertSyncDbContext db, IHttpContextAccessor http, DocumentStore files)
    {
        _db = db;
        _http = http;
        _files = files;
    }

    public string UserId =>
        _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<string?> SaveReminderAsync(ReminderFormViewModel model)
    {
        if (!DisplayLabels.TryPriority(model.Priority, out var priority)
            || !DisplayLabels.TryLeadTime(model.LeadTime, out var lead)
            || !DisplayLabels.TryRepeat(model.Repeat, out var recurring, out var recurrence)
            || model.DueDate is null
            || model.DueTime is null)
        {
            return "Check the reminder choices and try again.";
        }

        var category = await _db.Categories.FirstOrDefaultAsync(item =>
            item.UserId == UserId && item.Name == model.Category);
        if (category is null)
        {
            return "Choose one of your categories.";
        }

        var zone = UserClock.Find(await TimeZoneIdAsync());
        var dueUtc = UserClock.ToUtc(model.DueDate.Value, model.DueTime.Value, zone);
        var now = DateTime.UtcNow;
        Reminder reminder;
        if (model.Id is null)
        {
            reminder = new Reminder
            {
                UserId = UserId,
                CreatedAt = now
            };
            _db.Reminders.Add(reminder);
        }
        else
        {
            var existing = await _db.Reminders
                .Include(item => item.Alerts)
                .FirstOrDefaultAsync(item => item.Id == model.Id && item.UserId == UserId);
            if (existing is null)
            {
                return "That reminder was not found.";
            }

            reminder = existing;
        }

        reminder.CategoryId = category.Id;
        reminder.Title = model.Title!.Trim();
        reminder.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        reminder.DueAt = dueUtc;
        reminder.Priority = priority;
        reminder.LeadTime = lead;
        reminder.IsRecurring = recurring;
        reminder.RecurrenceType = recurrence;
        reminder.UpdatedAt = now;
        ScheduleAlert(reminder, AlertSchedule.NotifyAt(dueUtc, lead));
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<bool> CompleteReminderAsync(int id)
    {
        var reminder = await _db.Reminders
            .Include(item => item.Alerts)
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        if (reminder is null)
        {
            return false;
        }

        var now = DateTime.UtcNow;
        if (reminder.IsRecurring && reminder.RecurrenceType is { } recurrence)
        {
            reminder.DueAt = AlertSchedule.NextDue(reminder.DueAt, recurrence);
            reminder.IsCompleted = false;
            reminder.CompletedAt = null;
            ScheduleAlert(reminder, AlertSchedule.NotifyAt(reminder.DueAt, reminder.LeadTime));
        }
        else
        {
            reminder.IsCompleted = true;
            reminder.CompletedAt = now;
        }

        reminder.UpdatedAt = now;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteReminderAsync(int id)
    {
        var reminder = await _db.Reminders.FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        if (reminder is null)
        {
            return false;
        }

        _db.Reminders.Remove(reminder);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<string?> SaveCategoryAsync(string? name, string? description)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (await _db.Categories.AnyAsync(category => category.UserId == UserId && category.Name == trimmed))
        {
            return "You already have a category with that name.";
        }

        _db.Categories.Add(new Category
        {
            UserId = UserId,
            Name = trimmed,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> SaveFamilyAsync(FamilyFormViewModel model)
    {
        if (!DisplayLabels.TryRelationship(model.Relationship, out var relationship))
        {
            return "Choose a relationship.";
        }

        FamilyMember member;
        if (model.Id is null)
        {
            member = new FamilyMember
            {
                UserId = UserId,
                CreatedAt = DateTime.UtcNow
            };
            _db.FamilyMembers.Add(member);
        }
        else
        {
            var existing = await _db.FamilyMembers.FirstOrDefaultAsync(item => item.Id == model.Id && item.UserId == UserId);
            if (existing is null)
            {
                return "That family member was not found.";
            }

            member = existing;
        }

        member.Name = model.Name!.Trim();
        member.Relationship = relationship;
        member.DateOfBirth = model.DateOfBirth;
        member.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<(bool Found, string? Error)> DeleteFamilyAsync(int id)
    {
        var member = await _db.FamilyMembers
            .Include(item => item.Documents)
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        if (member is null)
        {
            return (false, null);
        }

        if (member.Documents.Count > 0)
        {
            return (true, "This member still has documents, so they cannot be deleted.");
        }

        _db.FamilyMembers.Remove(member);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<string?> SaveDocumentAsync(DocumentFormViewModel model)
    {
        if (model.File is null)
        {
            return "Choose a PDF, JPG, or PNG file.";
        }

        var uploadError = UploadRules.Validate(model.File.FileName, model.File.Length);
        if (uploadError is not null)
        {
            return uploadError;
        }

        if (!DisplayLabels.TryDocumentType(model.DocumentType, out var documentType))
        {
            return "Choose a document type.";
        }

        int? familyId = null;
        if (!string.IsNullOrWhiteSpace(model.FamilyMember))
        {
            var member = await _db.FamilyMembers.FirstOrDefaultAsync(item =>
                item.UserId == UserId && item.Name == model.FamilyMember);
            if (member is null)
            {
                return "Choose a family member from your list, or leave it personal.";
            }

            familyId = member.Id;
        }

        var stored = await _files.SaveAsync(UserId, model.File);
        _db.UserDocuments.Add(new UserDocument
        {
            UserId = UserId,
            FamilyMemberId = familyId,
            DocumentName = model.DocumentName!.Trim(),
            DocumentType = documentType,
            StoredFileName = stored.StoredFileName,
            OriginalFileName = Path.GetFileName(model.File.FileName),
            StoragePath = stored.StoragePath,
            ContentType = stored.ContentType,
            FileSize = model.File.Length,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            UploadedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<(UserDocument? Document, FileStream? Stream)> OpenDocumentAsync(int id)
    {
        var document = await _db.UserDocuments.FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        if (document is null || !Ownership.CanAccess(document.UserId, UserId))
        {
            return (null, null);
        }

        return (document, _files.Open(document.StoragePath));
    }

    public async Task<bool> DeleteDocumentAsync(int id)
    {
        var document = await _db.UserDocuments.FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        if (document is null)
        {
            return false;
        }

        _files.Delete(document.StoragePath);
        _db.UserDocuments.Remove(document);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MarkNotificationReadAsync(int id)
    {
        var notification = await _db.UserNotifications.FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        if (notification is null)
        {
            return false;
        }

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task MarkAllNotificationsReadAsync()
    {
        var rows = await _db.UserNotifications.Where(item => item.UserId == UserId && !item.IsRead).ToListAsync();
        var now = DateTime.UtcNow;
        foreach (var row in rows)
        {
            row.IsRead = true;
            row.ReadAt = now;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteNotificationAsync(int id)
    {
        var notification = await _db.UserNotifications.FirstOrDefaultAsync(item => item.Id == id && item.UserId == UserId);
        if (notification is null)
        {
            return false;
        }

        notification.ReminderAlertId = null;
        _db.UserNotifications.Remove(notification);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task SaveSettingsAsync(SettingsFormViewModel model)
    {
        var preference = await _db.UserPreferences.FirstOrDefaultAsync(item => item.UserId == UserId);
        if (preference is null)
        {
            preference = new UserPreference { UserId = UserId };
            _db.UserPreferences.Add(preference);
        }

        preference.TimeZone = model.TimeZone ?? "Asia/Kolkata";
        preference.InAppNotificationsEnabled = model.InAppNotificationsEnabled;
        preference.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private async Task<string?> TimeZoneIdAsync() =>
        await _db.UserPreferences
            .Where(preference => preference.UserId == UserId)
            .Select(preference => preference.TimeZone)
            .FirstOrDefaultAsync();

    private void ScheduleAlert(Reminder reminder, DateTime notifyAt)
    {
        if (AlertSchedule.IsDuplicate(reminder.Alerts.Select(alert => alert.NotifyAt), notifyAt))
        {
            var stale = reminder.Alerts.Where(alert => alert.ProcessedAt == null && alert.NotifyAt != notifyAt).ToList();
            _db.ReminderAlerts.RemoveRange(stale);
            return;
        }

        var pending = reminder.Alerts.Where(alert => alert.ProcessedAt == null).ToList();
        _db.ReminderAlerts.RemoveRange(pending);
        reminder.Alerts.Add(new ReminderAlert
        {
            NotifyAt = notifyAt
        });
    }
}
