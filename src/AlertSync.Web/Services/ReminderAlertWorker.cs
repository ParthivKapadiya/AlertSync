using AlertSync.Web.Data;
using AlertSync.Web.Hubs;
using AlertSync.Web.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlertSync.Web.Services;

public class ReminderAlertWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<ReminderAlertWorker> _logger;

    public ReminderAlertWorker(
        IServiceScopeFactory scopes,
        IHubContext<NotificationHub> hub,
        ILogger<ReminderAlertWorker> logger)
    {
        _scopes = scopes;
        _hub = hub;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessDueAlertsAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Reminder alerts could not be processed on this pass.");
            }

            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }

    public async Task ProcessDueAlertsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AlertSyncDbContext>();
        var now = DateTime.UtcNow;
        var due = await db.ReminderAlerts
            .Include(alert => alert.Reminder)
            .ThenInclude(reminder => reminder.Owner)
            .ThenInclude(owner => owner.Preference)
            .Where(alert => alert.ProcessedAt == null && alert.NotifyAt <= now && !alert.Reminder.IsCompleted)
            .OrderBy(alert => alert.NotifyAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        foreach (var alert in due)
        {
            if (await db.UserNotifications.AnyAsync(item => item.ReminderAlertId == alert.Id, cancellationToken))
            {
                alert.ProcessedAt = now;
                continue;
            }

            var preference = alert.Reminder.Owner.Preference;
            var notificationsOn = preference is null || preference.InAppNotificationsEnabled;
            alert.ProcessedAt = now;
            if (!notificationsOn)
            {
                continue;
            }

            var localDue = UserClock.ToLocal(alert.Reminder.DueAt, UserClock.Find(preference?.TimeZone));
            var notification = new UserNotification
            {
                UserId = alert.Reminder.UserId,
                ReminderId = alert.ReminderId,
                ReminderAlertId = alert.Id,
                Message = $"{alert.Reminder.Title} is due {localDue:dd MMM yyyy, HH:mm}.",
                IsRead = false,
                CreatedAt = now
            };
            db.UserNotifications.Add(notification);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogInformation(exception, "Skipped a duplicate alert for reminder {ReminderId}.", alert.ReminderId);
                db.Entry(notification).State = EntityState.Detached;
                alert.ProcessedAt = now;
                await db.SaveChangesAsync(cancellationToken);
                continue;
            }

            await _hub.Clients.User(alert.Reminder.UserId).SendAsync(
                "notification",
                new { message = notification.Message, reminderId = notification.ReminderId },
                cancellationToken);
        }

        if (due.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
