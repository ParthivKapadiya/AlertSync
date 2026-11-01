using AlertSync.Web.Services;
using AlertSync.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class CategoriesController : Controller
{
    private readonly ScreenReader _reader;
    private readonly UserRecords _records;

    public CategoriesController(ScreenReader reader, UserRecords records)
    {
        _reader = reader;
        _records = records;
    }

    public async Task<IActionResult> Index()
    {
        return View(new CategoryPageViewModel
        {
            Categories = await _reader.CategoriesAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] CategoryFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(Index), new CategoryPageViewModel
            {
                Form = form,
                Categories = await _reader.CategoriesAsync()
            });
        }

        var error = await _records.SaveCategoryAsync(form.Name, form.Description);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(nameof(Index), new CategoryPageViewModel
            {
                Form = form,
                Categories = await _reader.CategoriesAsync()
            });
        }

        TempData["LayoutNotice"] = "Category saved.";
        return RedirectToAction(nameof(Index));
    }
}
