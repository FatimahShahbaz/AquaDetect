using AquaDetect.Interfaces;
using AquaDetect.Models;
using Dapper;
using Microsoft.Data.SqlClient;
namespace AquaDetect.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly string _connectionString;

        public ReportRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        public async Task<IEnumerable<Report>> GetAllAsync()
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "SELECT * FROM Reports";

            return await connection.QueryAsync<Report>(sql);
        }

        public async Task<Report?> GetByIdAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "SELECT * FROM Reports WHERE Id = @Id";

            return await connection.QueryFirstOrDefaultAsync<Report>(
                sql, new { Id = id });
        }
        public async Task<IEnumerable<Report>> GetByUserIdAsync(string userId)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
        SELECT * FROM Reports
        WHERE UserId = @UserId
        ORDER BY CreatedAt DESC";

            return await connection.QueryAsync<Report>(
                sql, new { UserId = userId });
        }
        public async Task<int> AddAsync(Report report)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                INSERT INTO Reports
                (ReportCode, Description, Location, Severity, Status,
                 DuplicateCount, CreatedAt, UserId)
                VALUES
                (@ReportCode, @Description, @Location, @Severity, @Status,
                 @DuplicateCount, @CreatedAt, @UserId);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, report);
        }

        public async Task<bool> UpdateAsync(Report report)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                UPDATE Reports
                SET ReportCode = @ReportCode,
                    Description = @Description,
                    Location = @Location,
                    Severity = @Severity,
                    Status = @Status,
                    DuplicateCount = @DuplicateCount
                WHERE Id = @Id";

            int rowsAffected = await connection.ExecuteAsync(sql, report);

            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "DELETE FROM Reports WHERE Id = @Id";

            int rowsAffected = await connection.ExecuteAsync(
                sql, new { Id = id });

            return rowsAffected > 0;
        }
    }
}
