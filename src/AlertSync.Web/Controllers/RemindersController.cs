using AlertSync.Web.Layout;
using AlertSync.Web.Services;
using AlertSync.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class RemindersController : Controller
{
    private readonly ScreenReader _reader;
    private readonly UserRecords _records;

    public RemindersController(ScreenReader reader, UserRecords records)
    {
        _reader = reader;
        _records = records;
    }

    public async Task<IActionResult> Index(string? q, string? category, string? priority, string? status, string? sort)
    {
        var items = LayoutSampleCatalog.ApplyReminderFilters(
            await _reader.RemindersAsync(), q, category, priority, status, sort);

        return View(new ReminderListViewModel
        {
            Search = q,
            Category = category,
            Priority = priority,
            Status = status,
            Sort = sort == "title" ? "title" : "due",
            Items = items.ToList()
        });
    }

    public async Task<IActionResult> Upcoming()
    {
        var zone = await _reader.ZoneAsync();
        var now = UserClock.ToLocal(DateTime.UtcNow, zone);
        var items = (await _reader.RemindersAsync())
            .Where(item => !item.IsCompleted && item.DueAt >= now)
            .OrderBy(item => item.DueAt)
            .ToList();
        return View(items);
    }

    public async Task<IActionResult> Completed(string? q, string? category)
    {
        var items = LayoutSampleCatalog.ApplyReminderFilters(
                (await _reader.RemindersAsync()).Where(item => item.IsCompleted),
                q,
                category,
                null,
                null,
                "due")
            .OrderByDescending(item => item.CompletedAt)
            .ToList();

        ViewBag.Search = q;
        ViewBag.Category = category;
        return View(items);
    }

    public IActionResult Create()
    {
        return View(new ReminderFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReminderFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _records.SaveReminderAsync(model);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["LayoutNotice"] = "Reminder saved.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var reminder = await _reader.ReminderAsync(id);
        if (reminder is null)
        {
            return View("NotFound");
        }

        return View(ToForm(reminder));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ReminderFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _records.SaveReminderAsync(model);
        if (error == "That reminder was not found.")
        {
            return View("NotFound");
        }

        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["LayoutNotice"] = "Reminder updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var reminder = await _reader.ReminderAsync(id);
        return reminder is null ? View("NotFound") : View(reminder);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        if (!await _records.CompleteReminderAsync(id))
        {
            return View("NotFound");
        }

        TempData["LayoutNotice"] = "Reminder marked completed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _records.DeleteReminderAsync(id))
        {
            return View("NotFound");
        }

        TempData["LayoutNotice"] = "Reminder deleted.";
        return RedirectToAction(nameof(Index));
    }

    private static ReminderFormViewModel ToForm(ReminderSample reminder) => new()
    {
        Id = reminder.Id,
        Title = reminder.Title,
        Description = reminder.Description,
        DueDate = DateOnly.FromDateTime(reminder.DueAt),
        DueTime = TimeOnly.FromDateTime(reminder.DueAt),
        Category = reminder.Category,
        Priority = reminder.Priority,
        LeadTime = reminder.LeadTime,
        Repeat = reminder.Repeat
    };
}
