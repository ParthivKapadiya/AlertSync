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
}
