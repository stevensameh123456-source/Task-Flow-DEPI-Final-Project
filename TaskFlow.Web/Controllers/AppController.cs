using System.Security.Claims;

namespace TaskFlow.Web.Controllers;

/// <summary>Base class: who is the current user + small helpers for the toast messages.</summary>
public abstract class AppController : Controller
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();
    protected string UserEmail => User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    protected void Success(string message) => TempData["Success"] = message;
    protected void Info(string message) => TempData["Info"] = message;

    /// <summary>Back to the page the form came from (only local urls), otherwise to the given action.</summary>
    protected IActionResult Back(string? returnUrl, string action, string controller, object? routeValues = null) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(action, controller, routeValues);

    protected static bool IsChecked(string? value) =>
        !string.IsNullOrEmpty(value) && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
}
