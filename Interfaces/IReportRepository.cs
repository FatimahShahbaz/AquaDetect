using AquaDetect.Models;
namespace AquaDetect.Interfaces
{
    public interface IReportRepository
    {
        Task<IEnumerable<Report>> GetAllAsync();

        Task<Report?> GetByIdAsync(int id);
        Task<IEnumerable<Report>> GetByUserIdAsync(string userId);

        Task<int> AddAsync(Report report);

        Task<bool> UpdateAsync(Report report);

        Task<bool> DeleteAsync(int id);
    }
}
