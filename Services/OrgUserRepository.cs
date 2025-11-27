using MailUserFoldersQueryFunctionApp.Interfaces;
using MailUserFoldersQueryFunctionApp.Models;
using Dapper;
using Microsoft.Extensions.Logging;
using System;
using System.Data;
using System.Threading.Tasks;

namespace MailUserFoldersQueryFunctionApp.Services
{
    /// <summary>  
    /// Implements <see cref="IOrgUserRepository"/> using Dapper for PostgreSQL access.  
    /// </summary>  
    public class OrgUserRepository : IOrgUserRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<OrgUserRepository> _logger;
        private readonly ICustomTelemetry _telemetry;

        public OrgUserRepository(IDbConnectionFactory connectionFactory, ILogger<OrgUserRepository> logger, ICustomTelemetry telemetry)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
            _telemetry = telemetry;
        }

        public async Task<OrgUser?> GetByIdAsync(string userId)
        {
            const string sql = "SELECT * FROM orguser WHERE id = @UserId";
            using var conn = _connectionFactory.CreateConnection();

            try
            {
                _telemetry.TrackEvent("OrgUser.Fetch.Start", new Dictionary<string, string> { { "UserId", userId } });
                var user = await conn.QuerySingleOrDefaultAsync<OrgUser>(sql, new { UserId = userId });
                _telemetry.TrackEvent("OrgUser.Fetch.Success", new Dictionary<string, string> { { "UserId", userId }, { "Found", (user != null).ToString() } });
                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching OrgUser with ID {UserId}", userId);
                _telemetry.TrackException(ex, new Dictionary<string, string> { { "UserId", userId } });
                throw;
            }
        }
    }
}