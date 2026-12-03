namespace TaskFlow.Web.Controllers;

public class NotificationsController : AppController
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications) => _notifications = notifications;

    public async Task<IActionResult> Index() => View(await _notifications.GetForUserAsync(UserId));

    [HttpPost]
    public async Task<IActionResult> MarkAllRead(string? returnUrl)
    {
        var count = await _notifications.MarkAllReadAsync(UserId);
        if (count > 0) Success("All notifications were marked as read.");
        return Back(returnUrl, nameof(Index), "Notifications");
    }

    [HttpPost]
    public async Task<IActionResult> Open(int id)
    {
        var notification = (await _notifications.GetForUserAsync(UserId))
            .FirstOrDefault(n => n.Id == id);
        if (notification == null) return NotFound();

        await _notifications.MarkReadAsync(UserId, id);
        if (!string.IsNullOrWhiteSpace(notification.Link) && Url.IsLocalUrl(notification.Link))
            return LocalRedirect(notification.Link);
        return RedirectToAction(nameof(Index));
    }
}
