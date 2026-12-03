
using AquaDetect.Models;

namespace AquaDetect.Interfaces
{
    public interface INotificationRepository : IRepository<Notification>
    {
        Task<IEnumerable<Notification>> GetByUserIdAsync(string userId);

        Task<int> AddAsync(Notification notification);

        Task<bool> MarkAsReadAsync(int id, string userId);

        Task<bool> DeleteAsync(int id, string userId);
    }
}
