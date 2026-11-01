using AlertSync.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class NotificationsController : Controller
{
    private readonly ScreenReader _reader;
    private readonly UserRecords _records;

    public NotificationsController(ScreenReader reader, UserRecords records)
    {
        _reader = reader;
        _records = records;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _reader.NotificationsAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id)
    {
        if (!await _records.MarkNotificationReadAsync(id))
        {
            return View("NotFound");
        }

        TempData["LayoutNotice"] = "Notification marked as read.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        await _records.MarkAllNotificationsReadAsync();
        TempData["LayoutNotice"] = "All notifications marked as read.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _records.DeleteNotificationAsync(id))
        {
            return View("NotFound");
        }

        TempData["LayoutNotice"] = "Notification deleted.";
        return RedirectToAction(nameof(Index));
    }
}
