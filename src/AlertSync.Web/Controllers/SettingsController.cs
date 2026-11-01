using AlertSync.Web.Layout;
using AlertSync.Web.Services;
using AlertSync.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class SettingsController : Controller
{
    private readonly ScreenReader _reader;
    private readonly UserRecords _records;

    public SettingsController(ScreenReader reader, UserRecords records)
    {
        _reader = reader;
        _records = records;
    }

    public async Task<IActionResult> Index()
    {
        var preference = await _reader.PreferenceAsync();
        return View(new SettingsFormViewModel
        {
            TimeZone = preference?.TimeZone ?? "Asia/Kolkata",
            InAppNotificationsEnabled = preference?.InAppNotificationsEnabled ?? true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SettingsFormViewModel model)
    {
        if (!LayoutSampleCatalog.TimeZones.Contains(model.TimeZone ?? string.Empty))
        {
            ModelState.AddModelError(nameof(model.TimeZone), "Choose a time zone from the list.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _records.SaveSettingsAsync(model);
        TempData["LayoutNotice"] = "Settings saved.";
        return RedirectToAction(nameof(Index));
    }
}
