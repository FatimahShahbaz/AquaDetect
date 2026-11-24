
using AquaDetect.Interfaces;
using AquaDetect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AquaDetect.Controllers
{
    [Authorize(Roles = "Reporter")]
    public class NotificationsController : Controller
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly UserManager<AquaDetect.Data.ApplicationUser> _userManager;

        public NotificationsController(
            INotificationRepository notificationRepository,
            UserManager<AquaDetect.Data.ApplicationUser> userManager)
        {
            _notificationRepository = notificationRepository;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var notifications =
                (await _notificationRepository.GetByUserIdAsync(userId!))
                .ToList();

            var viewModel = new NotificationViewModel
            {
                Notifications = notifications,
                UnreadCount = notifications.Count(n => !n.IsRead)
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = _userManager.GetUserId(User);

            var updated = await _notificationRepository.MarkAsReadAsync(
                id, userId!);

            if (!updated)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            var deleted = await _notificationRepository.DeleteAsync(
                id, userId!);

            if (!deleted)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
