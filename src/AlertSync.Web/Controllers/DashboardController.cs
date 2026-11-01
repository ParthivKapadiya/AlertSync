using AlertSync.Web.Layout;
using AlertSync.Web.Services;
using AlertSync.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class DashboardController : Controller
{
    private readonly ScreenReader _reader;

    public DashboardController(ScreenReader reader)
    {
        _reader = reader;
    }

    public async Task<IActionResult> Index()
    {
        var reminders = await _reader.RemindersAsync();
        var documents = await _reader.DocumentsAsync();
        var notifications = await _reader.NotificationsAsync();
        var zone = await _reader.ZoneAsync();
        var today = UserClock.ToLocal(DateTime.UtcNow, zone).Date;

        return View(new DashboardViewModel
        {
            TotalReminders = reminders.Count,
            Pending = reminders.Count(item => item.Status == "Pending"),
            Completed = reminders.Count(item => item.Status == "Completed"),
            Overdue = reminders.Count(item => item.Status == "Overdue"),
            Documents = documents.Count,
            Today = reminders.Where(item => !item.IsCompleted && item.DueAt.Date == today).OrderBy(item => item.DueAt).ToList(),
            Upcoming = reminders.Where(item => !item.IsCompleted && item.DueAt >= today).OrderBy(item => item.DueAt).Take(4).ToList(),
            Recent = reminders.OrderByDescending(item => item.CreatedAt).Take(4).ToList(),
            Notifications = notifications.Take(4).ToList()
        });
    }
}
