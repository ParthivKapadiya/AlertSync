using AlertSync.Web.Services;
using AlertSync.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class FamilyController : Controller
{
    private readonly ScreenReader _reader;
    private readonly UserRecords _records;

    public FamilyController(ScreenReader reader, UserRecords records)
    {
        _reader = reader;
        _records = records;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var items = (await _reader.FamilyAsync()).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            items = items.Where(item =>
                item.Name.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)
                || item.Relationship.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        ViewBag.Search = q;
        return View(items.ToList());
    }

    public IActionResult Create()
    {
        return View(new FamilyFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FamilyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _records.SaveFamilyAsync(model);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["LayoutNotice"] = "Family member saved.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var member = await _reader.FamilyMemberAsync(id);
        if (member is null)
        {
            return View("NotFound");
        }

        return View(new FamilyFormViewModel
        {
            Id = member.Id,
            Name = member.Name,
            Relationship = member.Relationship,
            DateOfBirth = member.DateOfBirth,
            Notes = member.Notes
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FamilyFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _records.SaveFamilyAsync(model);
        if (error == "That family member was not found.")
        {
            return View("NotFound");
        }

        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        TempData["LayoutNotice"] = "Family member updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (found, error) = await _records.DeleteFamilyAsync(id);
        if (!found)
        {
            return View("NotFound");
        }

        TempData["LayoutNotice"] = error ?? "Family member deleted.";
        return RedirectToAction(nameof(Index));
    }
}
