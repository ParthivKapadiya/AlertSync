using System.Security.Claims;
using AlertSync.Web.Services;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AlertSync.Web.Filters;

public class ShellFilter : IAsyncActionFilter
{
    private readonly ScreenReader _reader;

    public ShellFilter(ScreenReader reader)
    {
        _reader = reader;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated == true
            && !string.IsNullOrEmpty(_reader.UserId))
        {
            var name = context.HttpContext.User.FindFirstValue("FullName")
                ?? context.HttpContext.User.Identity?.Name
                ?? "AlertSync";
            context.HttpContext.Items["ShellPrepared"] = true;
            if (context.Controller is Microsoft.AspNetCore.Mvc.Controller controller)
            {
                controller.ViewData["ShellName"] = name;
                controller.ViewData["Initials"] = Initials(name);
                controller.ViewData["Unread"] = await _reader.UnreadCountAsync();
                controller.ViewData["CategoryNames"] = await _reader.CategoryNamesAsync();
                controller.ViewData["FamilyMembers"] = await _reader.FamilyAsync();
            }
        }

        await next();
    }

    private static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return "AS";
        }

        if (parts.Length == 1)
        {
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        }

        return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
    }
}
