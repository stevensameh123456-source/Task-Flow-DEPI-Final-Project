using Microsoft.AspNetCore.Mvc;

namespace TaskFlow.Web.ViewComponents;

/// <summary>The bell of the top bar: the unread counter and the latest notifications.</summary>
public class NotificationsViewComponent : ViewComponent
{
    private readonly INotificationService _notifications;

    public NotificationsViewComponent(INotificationService notifications) => _notifications = notifications;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.UserId();
        if (string.IsNullOrEmpty(userId)) return Content(string.Empty);

        var all = await _notifications.GetForUserAsync(userId);
        return View(new NotificationBellVM { Unread = all.Count(n => !n.IsRead), Latest = all.Take(6).ToList() });
    }
}
