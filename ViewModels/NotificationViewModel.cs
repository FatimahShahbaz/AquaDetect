using AquaDetect.Models;

namespace AquaDetect.ViewModels
{
    public class NotificationViewModel
    {
        public IEnumerable<Notification> Notifications { get; set; }
            = new List<Notification>();

        public int UnreadCount { get; set; }
    }
}