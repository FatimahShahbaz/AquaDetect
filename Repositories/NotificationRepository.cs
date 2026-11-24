
using AquaDetect.Interfaces;
using AquaDetect.Models;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AquaDetect.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly string _connectionString;

        public NotificationRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        public async Task<IEnumerable<Notification>> GetByUserIdAsync(string userId)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                SELECT *
                FROM Notifications
                WHERE UserId = @UserId
                ORDER BY CreatedAt DESC";

            return await connection.QueryAsync<Notification>(
                sql, new { UserId = userId });
        }

        public async Task<int> AddAsync(Notification notification)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                INSERT INTO Notifications
                (UserId, Message, ReportId, IsRead, CreatedAt)
                VALUES
                (@UserId, @Message, @ReportId, @IsRead, @CreatedAt);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, notification);
        }

        public async Task<bool> MarkAsReadAsync(int id, string userId)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                UPDATE Notifications
                SET IsRead = 1
                WHERE Id = @Id AND UserId = @UserId";

            int rowsAffected = await connection.ExecuteAsync(
                sql, new { Id = id, UserId = userId });

            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id, string userId)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"
                DELETE FROM Notifications
                WHERE Id = @Id AND UserId = @UserId";

            int rowsAffected = await connection.ExecuteAsync(
                sql, new { Id = id, UserId = userId });

            return rowsAffected > 0;
        }
    }
}
