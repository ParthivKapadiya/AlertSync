using AlertSync.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class CalendarController : Controller
{
    private readonly ScreenReader _reader;

    public CalendarController(ScreenReader reader)
    {
        _reader = reader;
    }

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> Events()
    {
        var events = (await _reader.RemindersAsync()).Select(reminder => new
        {
            id = reminder.Id,
            title = reminder.Title,
            start = reminder.DueAt.ToString("yyyy-MM-ddTHH:mm:ss"),
            url = Url.Action("Details", "Reminders", new { id = reminder.Id }),
            className = CssClassFor(reminder.Priority, reminder.IsCompleted)
        });

        return Json(events);
    }

    private static string CssClassFor(string priority, bool completed)
    {
        if (completed)
        {
            return "event-done";
        }

        return priority switch
        {
            "High" => "event-high",
            "Medium" => "event-medium",
            _ => "event-low"
        };
    }
}
