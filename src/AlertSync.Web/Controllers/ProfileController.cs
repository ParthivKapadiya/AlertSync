using AlertSync.Web.Models;
using AlertSync.Web.Services;
using AlertSync.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AlertSync.Web.Controllers;

public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ScreenReader _reader;

    public ProfileController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, ScreenReader reader)
    {
        _users = users;
        _signIn = signIn;
        _reader = reader;
    }

    public async Task<IActionResult> Index()
    {
        var user = await CurrentUserAsync();
        if (user is null)
        {
            return Challenge();
        }

        var preference = await _reader.PreferenceAsync();
        ViewData["FullName"] = user.FullName;
        ViewData["Email"] = user.Email;
        ViewData["Phone"] = string.IsNullOrWhiteSpace(user.PhoneNumber) ? "Not set" : user.PhoneNumber;
        ViewData["TimeZone"] = preference?.TimeZone ?? "Asia/Kolkata";
        return View();
    }

    public async Task<IActionResult> Edit()
    {
        var user = await CurrentUserAsync();
        if (user is null)
        {
            return Challenge();
        }

        return View(new ProfileFormViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileFormViewModel model)
    {
        var user = await CurrentUserAsync();
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        user.FullName = model.FullName!.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _signIn.RefreshSignInAsync(user);
        TempData["LayoutNotice"] = "Profile saved.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var user = await CurrentUserAsync();
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _users.ChangePasswordAsync(user, model.CurrentPassword!, model.NewPassword!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _signIn.RefreshSignInAsync(user);
        TempData["LayoutNotice"] = "Password changed.";
        return RedirectToAction(nameof(Index));
    }

    private Task<ApplicationUser?> CurrentUserAsync() => _users.GetUserAsync(User);
}
