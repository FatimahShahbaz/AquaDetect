
using AquaDetect.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AquaDetect.ViewComponents
{
    public class NotificationViewComponent : ViewComponent
    {
        private readonly INotificationRepository _notificationRepository;

        public NotificationViewComponent(
            INotificationRepository notificationRepository)
        {
            _notificationRepository = notificationRepository;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (!User.Identity!.IsAuthenticated)
                return Content(string.Empty);

            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Content(string.Empty);

            var notifications = await _notificationRepository.GetByUserIdAsync(userId);

            int unreadCount = notifications.Count(n => !n.IsRead);

            return View(unreadCount);
        }
    }
}
