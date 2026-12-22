
using AquaDetect.Interfaces;
using AquaDetect.Models;
using AquaDetect.Data;
using Microsoft.EntityFrameworkCore;

namespace AquaDetect.Repositories
{
    public class ReportRepository : Repository<Report>, IReportRepository
    {
        private readonly ApplicationDbContext _context;

        public ReportRepository(ApplicationDbContext context)
            : base(context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Report>> GetByUserIdAsync(string userId)
        {
            return await _context.Reports
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<int> AddAsync(Report report)
        {
            await _context.Reports.AddAsync(report);
            await _context.SaveChangesAsync();

            return report.Id;
        }

        public async Task<List<Report>> GetNearbyReportsAsync(
            double latitude,
            double longitude,
            double radiusInMeters)
        {
            const double earthRadius = 6371000;

            var reports = await _context.Reports
                .Where(r => r.Latitude != null && r.Longitude != null)
                .ToListAsync();

            return reports
                .Where(r =>
                {
                    double lat1 = latitude * Math.PI / 180;
                    double lat2 = r.Latitude!.Value * Math.PI / 180;

                    double deltaLat =
                        (r.Latitude.Value - latitude) * Math.PI / 180;

                    double deltaLon =
                        (r.Longitude!.Value - longitude) * Math.PI / 180;

                    double a =
                        Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2) +
                        Math.Cos(lat1) * Math.Cos(lat2) *
                        Math.Sin(deltaLon / 2) * Math.Sin(deltaLon / 2);

                    double c = 2 * Math.Atan2(
                        Math.Sqrt(a),
                        Math.Sqrt(1 - a));

                    double distance = earthRadius * c;

                    return distance <= radiusInMeters;
                })
                .ToList();
        }
    }
}
