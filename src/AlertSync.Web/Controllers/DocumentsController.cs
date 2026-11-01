using AlertSync.Web.Services;
using AlertSync.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class DocumentsController : Controller
{
    private readonly ScreenReader _reader;
    private readonly UserRecords _records;

    public DocumentsController(ScreenReader reader, UserRecords records)
    {
        _reader = reader;
        _records = records;
    }

    public async Task<IActionResult> Index(string? q, string? type, string? member)
    {
        var items = (await _reader.DocumentsAsync()).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            items = items.Where(item => item.Name.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            items = items.Where(item => item.Type == type);
        }

        if (member == "personal")
        {
            items = items.Where(item => item.IsPersonal);
        }
        else if (!string.IsNullOrWhiteSpace(member))
        {
            items = items.Where(item => item.FamilyMember == member);
        }

        ViewBag.Search = q;
        ViewBag.Type = type;
        ViewBag.Member = member;
        return View(items.OrderByDescending(item => item.UploadedAt).ToList());
    }

    public IActionResult Create()
    {
        return View(new DocumentFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Create(DocumentFormViewModel model)
    {
        if (model.File is not null)
        {
            var uploadError = UploadRules.Validate(model.File.FileName, model.File.Length);
            if (uploadError is not null)
            {
                ModelState.AddModelError(nameof(model.File), uploadError);
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var error = await _records.SaveDocumentAsync(model);
        if (error is not null)
        {
            ModelState.AddModelError(nameof(model.File), error);
            return View(model);
        }

        TempData["LayoutNotice"] = "Document saved.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var document = await _reader.DocumentAsync(id);
        return document is null ? View("NotFound") : View(document);
    }

    public async Task<IActionResult> Download(int id)
    {
        var (document, stream) = await _records.OpenDocumentAsync(id);
        if (document is null || stream is null)
        {
            return NotFound();
        }

        return File(stream, document.ContentType, document.OriginalFileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _records.DeleteDocumentAsync(id))
        {
            return View("NotFound");
        }

        TempData["LayoutNotice"] = "Document deleted.";
        return RedirectToAction(nameof(Index));
    }
}
