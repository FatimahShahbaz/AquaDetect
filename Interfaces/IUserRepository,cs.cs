
using AquaDetect.Data;

namespace AquaDetect.Interfaces
{
    public interface IUserRepository
    {
        Task<ApplicationUser?> GetByIdAsync(string id);

        Task<IEnumerable<ApplicationUser>> GetAllAsync();
    }
}
