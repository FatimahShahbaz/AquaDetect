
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
    }
}
