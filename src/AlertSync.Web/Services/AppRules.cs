using AlertSync.Web.Models;

namespace AlertSync.Web.Services;

public static class ReminderStatus
{
    public static string For(bool isCompleted, DateTime dueUtc, DateTime utcNow)
    {
        if (isCompleted)
        {
            return "Completed";
        }

        return dueUtc < utcNow ? "Overdue" : "Pending";
    }
}

public static class Ownership
{
    public static bool CanAccess(string? ownerId, string? currentUserId) =>
        !string.IsNullOrEmpty(ownerId)
        && !string.IsNullOrEmpty(currentUserId)
        && ownerId == currentUserId;
}

public static class UploadRules
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];

    public static string? Validate(string? fileName, long length)
    {
        if (length <= 0)
        {
            return "Choose a PDF, JPG, or PNG file.";
        }

        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return "Only PDF, JPG, JPEG, and PNG files are allowed.";
        }

        if (length > MaxBytes)
        {
            return "The file must be 5 MB or smaller.";
        }

        return null;
    }

    public static string ContentTypeFor(string extension) => extension.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        _ => "application/octet-stream"
    };

    public static string SizeLabel(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.#} KB";
        }

        return $"{bytes / (1024.0 * 1024.0):0.#} MB";
    }
}

public static class AlertSchedule
{
    public static DateTime NotifyAt(DateTime dueUtc, ReminderLeadTime leadTime) =>
        dueUtc.AddMinutes(-(int)leadTime);

    public static bool IsDuplicate(IEnumerable<DateTime> existingNotifyTimes, DateTime notifyAt) =>
        existingNotifyTimes.Any(time => time == notifyAt);

    public static DateTime NextDue(DateTime dueUtc, RecurrenceType recurrence) => recurrence switch
    {
        RecurrenceType.Daily => dueUtc.AddDays(1),
        RecurrenceType.Weekly => dueUtc.AddDays(7),
        RecurrenceType.Monthly => dueUtc.AddMonths(1),
        RecurrenceType.Yearly => dueUtc.AddYears(1),
        _ => dueUtc.AddDays(1)
    };
}

public static class UserClock
{
    public static TimeZoneInfo Find(string? timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(timeZoneId) ? "Asia/Kolkata" : timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
    }

    public static DateTime ToLocal(DateTime utc, TimeZoneInfo zone)
    {
        var value = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(value, zone);
    }

    public static DateTime ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }
}

public static class DisplayLabels
{
    public static string LeadTime(ReminderLeadTime lead) => lead switch
    {
        ReminderLeadTime.ThirtyMinutes => "30 minutes before",
        ReminderLeadTime.OneHour => "1 hour before",
        ReminderLeadTime.OneDay => "1 day before",
        ReminderLeadTime.ThreeDays => "3 days before",
        ReminderLeadTime.OneWeek => "1 week before",
        ReminderLeadTime.OneMonth => "1 month before",
        _ => "1 hour before"
    };

    public static bool TryLeadTime(string? label, out ReminderLeadTime lead)
    {
        foreach (var value in Enum.GetValues<ReminderLeadTime>())
        {
            if (LeadTime(value).Equals(label, StringComparison.OrdinalIgnoreCase))
            {
                lead = value;
                return true;
            }
        }

        lead = ReminderLeadTime.OneHour;
        return false;
    }

    public static string Repeat(bool isRecurring, RecurrenceType? recurrence) =>
        !isRecurring || recurrence is null ? "Does not repeat" : recurrence.Value.ToString();

    public static bool TryRepeat(string? label, out bool isRecurring, out RecurrenceType? recurrence)
    {
        if (string.IsNullOrWhiteSpace(label) || label.Equals("Does not repeat", StringComparison.OrdinalIgnoreCase))
        {
            isRecurring = false;
            recurrence = null;
            return true;
        }

        if (Enum.TryParse<RecurrenceType>(label, true, out var parsed))
        {
            isRecurring = true;
            recurrence = parsed;
            return true;
        }

        isRecurring = false;
        recurrence = null;
        return false;
    }

    public static string DocumentTypeLabel(DocumentType type) => type switch
    {
        DocumentType.PanCard => "PAN Card",
        DocumentType.DrivingLicence => "Driving Licence",
        _ => type.ToString()
    };

    public static bool TryDocumentType(string? label, out DocumentType type)
    {
        foreach (var value in Enum.GetValues<DocumentType>())
        {
            if (DocumentTypeLabel(value).Equals(label, StringComparison.OrdinalIgnoreCase))
            {
                type = value;
                return true;
            }
        }

        type = DocumentType.Other;
        return false;
    }

    public static bool TryRelationship(string? label, out RelationshipType relationship) =>
        Enum.TryParse(label, true, out relationship);

    public static bool TryPriority(string? label, out Priority priority) =>
        Enum.TryParse(label, true, out priority);
}
