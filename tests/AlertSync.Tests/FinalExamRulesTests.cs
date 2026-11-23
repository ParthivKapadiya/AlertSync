using AlertSync.Web.Models;
using Xunit;
using AlertSync.Web.Services;

namespace AlertSync.Tests;

public class FinalExamRulesTests
{
    [Fact]
    public void Overdue_is_calculated_and_not_stored()
    {
        var now = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal("Pending", ReminderStatus.For(false, now.AddHours(1), now));
        Assert.Equal("Overdue", ReminderStatus.For(false, now.AddMinutes(-1), now));
        Assert.Equal("Completed", ReminderStatus.For(true, now.AddDays(-2), now));
    }

    [Theory]
    [InlineData("owner-1", "owner-1", true)]
    [InlineData("owner-1", "owner-2", false)]
    [InlineData("owner-1", "", false)]
    [InlineData("", "owner-1", false)]
    public void A_user_can_open_only_their_own_rows(string ownerId, string currentUserId, bool allowed)
    {
        Assert.Equal(allowed, Ownership.CanAccess(ownerId, currentUserId));
    }

    [Fact]
    public void Upload_accepts_pdf_jpg_jpeg_and_png_up_to_5_mb()
    {
        Assert.Null(UploadRules.Validate("policy.pdf", 1024));
        Assert.Null(UploadRules.Validate("scan.JPG", UploadRules.MaxBytes));
        Assert.Null(UploadRules.Validate("photo.jpeg", 20));
        Assert.Null(UploadRules.Validate("card.png", 20));
    }

    [Fact]
    public void Upload_rejects_missing_wrong_type_and_oversized_files()
    {
        Assert.NotNull(UploadRules.Validate("notes.pdf", 0));
        Assert.NotNull(UploadRules.Validate("notes.exe", 100));
        Assert.NotNull(UploadRules.Validate("notes.pdf", UploadRules.MaxBytes + 1));
    }

    [Fact]
    public void The_same_reminder_and_notify_time_is_a_duplicate_alert()
    {
        var due = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
        var notifyAt = AlertSchedule.NotifyAt(due, ReminderLeadTime.OneDay);
        var existing = new[] { notifyAt };

        Assert.True(AlertSchedule.IsDuplicate(existing, notifyAt));
        Assert.False(AlertSchedule.IsDuplicate(existing, notifyAt.AddMinutes(1)));
    }

    [Fact]
    public void A_daily_reminder_moves_forward_by_one_day()
    {
        var due = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
        Assert.Equal(due.AddDays(1), AlertSchedule.NextDue(due, RecurrenceType.Daily));
    }

    [Theory]
    [InlineData(ReminderLeadTime.ThirtyMinutes, 30, "30 minutes before")]
    [InlineData(ReminderLeadTime.OneHour, 60, "1 hour before")]
    [InlineData(ReminderLeadTime.OneDay, 1440, "1 day before")]
    [InlineData(ReminderLeadTime.ThreeDays, 4320, "3 days before")]
    [InlineData(ReminderLeadTime.OneWeek, 10080, "1 week before")]
    [InlineData(ReminderLeadTime.OneMonth, 43200, "1 month before")]
    public void All_six_advance_timings_calculate_correct_notification_times(ReminderLeadTime leadTime, int expectedMinutes, string expectedLabel)
    {
        var dueUtc = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
        var notifyAt = AlertSchedule.NotifyAt(dueUtc, leadTime);

        Assert.Equal(dueUtc.AddMinutes(-expectedMinutes), notifyAt);
        Assert.Equal(expectedLabel, DisplayLabels.LeadTime(leadTime));

        Assert.True(DisplayLabels.TryLeadTime(expectedLabel, out var parsed));
        Assert.Equal(leadTime, parsed);
    }

    [Theory]
    [InlineData(RecurrenceType.Daily, 1, 0, 0)]
    [InlineData(RecurrenceType.Weekly, 7, 0, 0)]
    [InlineData(RecurrenceType.Monthly, 0, 1, 0)]
    [InlineData(RecurrenceType.Yearly, 0, 0, 1)]
    public void All_recurrence_types_advance_due_date_correctly(RecurrenceType recurrence, int days, int months, int years)
    {
        var due = new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc);
        var expected = due.AddDays(days).AddMonths(months).AddYears(years);
        Assert.Equal(expected, AlertSchedule.NextDue(due, recurrence));
    }

    [Theory]
    [InlineData(".pdf", "application/pdf")]
    [InlineData(".PDF", "application/pdf")]
    [InlineData(".jpg", "image/jpeg")]
    [InlineData(".jpeg", "image/jpeg")]
    [InlineData(".png", "image/png")]
    [InlineData(".PNG", "image/png")]
    [InlineData(".txt", "application/octet-stream")]
    public void Upload_rules_map_content_type_correctly(string extension, string expectedContentType)
    {
        Assert.Equal(expectedContentType, UploadRules.ContentTypeFor(extension));
    }

    [Fact]
    public void Size_labels_are_human_readable()
    {
        Assert.Equal("500 B", UploadRules.SizeLabel(500));
        Assert.Equal("1.5 KB", UploadRules.SizeLabel(1536));
        Assert.Equal("2 MB", UploadRules.SizeLabel(2 * 1024 * 1024));
    }

    [Fact]
    public void Local_and_utc_clock_conversions_preserve_time_instant()
    {
        var zone = UserClock.Find("Asia/Kolkata");
        var date = new DateOnly(2026, 11, 23);
        var time = new TimeOnly(15, 30);
        var utc = UserClock.ToUtc(date, time, zone);

        // 15:30 IST is 10:00 UTC (IST is UTC+5:30)
        Assert.Equal(new DateTime(2026, 11, 23, 10, 0, 0, DateTimeKind.Utc), utc);

        var local = UserClock.ToLocal(utc, zone);
        Assert.Equal(new DateTime(2026, 11, 23, 15, 30, 0), local);
    }

    [Theory]
    [InlineData("PAN Card", DocumentType.PanCard, true)]
    [InlineData("Driving Licence", DocumentType.DrivingLicence, true)]
    [InlineData("Aadhaar", DocumentType.Aadhaar, true)]
    [InlineData("InvalidType", DocumentType.Other, false)]
    public void Document_type_labels_parse_reliably(string label, DocumentType expectedType, bool expectedSuccess)
    {
        var success = DisplayLabels.TryDocumentType(label, out var parsed);
        Assert.Equal(expectedSuccess, success);
        Assert.Equal(expectedType, parsed);
    }
}
