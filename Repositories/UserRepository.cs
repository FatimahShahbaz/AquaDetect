
using AquaDetect.Data;
using AquaDetect.Interfaces;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AquaDetect.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly string _connectionString;

        public UserRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        public async Task<ApplicationUser?> GetByIdAsync(string id)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "SELECT * FROM AspNetUsers WHERE Id = @Id";

            return await connection.QueryFirstOrDefaultAsync<ApplicationUser>(
                sql, new { Id = id });
        }

        public async Task<IEnumerable<ApplicationUser>> GetAllAsync()
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = "SELECT * FROM AspNetUsers";

            return await connection.QueryAsync<ApplicationUser>(sql);
        }
    }
}
