
using AquaDetect.Models;

namespace AquaDetect.Interfaces
{
    public interface IReportRepository : IRepository<Report>
    {
        Task<IEnumerable<Report>> GetByUserIdAsync(string userId);

        Task<int> AddAsync(Report report);

        Task<List<Report>> GetNearbyReportsAsync(
            double latitude,
            double longitude,
            double radiusInMeters);
    }
}
