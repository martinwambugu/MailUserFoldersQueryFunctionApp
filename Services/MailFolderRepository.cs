using MailUserFoldersQueryFunctionApp.Interfaces;
using MailUserFoldersQueryFunctionApp.Models;
using Dapper;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace MailUserFoldersQueryFunctionApp.Services
{
    /// <summary>  
    /// Implements <see cref="IMailFolderRepository"/> using Dapper for PostgreSQL.  
    /// </summary>  
    public class MailFolderRepository : IMailFolderRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<MailFolderRepository> _logger;
        private readonly ICustomTelemetry _telemetry;

        public MailFolderRepository(IDbConnectionFactory connectionFactory, ILogger<MailFolderRepository> logger, ICustomTelemetry telemetry)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
            _telemetry = telemetry;
        }

        public async Task<IEnumerable<MailFolder>> GetByOrgUserIdAsync(string orgUserId)
        {
            const string sql = "SELECT * FROM mailfolders WHERE orguserid = @OrgUserId";
            using var conn = _connectionFactory.CreateConnection();

            try
            {
                _telemetry.TrackEvent("MailFolder.Fetch.Start", new Dictionary<string, string> { { "OrgUserId", orgUserId } });
                var folders = await conn.QueryAsync<MailFolder>(sql, new { OrgUserId = orgUserId });
                var folderList = folders?.ToList() ?? new List<MailFolder>();
                _telemetry.TrackMetric("MailFolder.Count", folderList.Count);
                _logger.LogInformation("Fetched {Count} mail folders for OrgUser {OrgUserId}", folderList.Count, orgUserId);
                return folderList;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching mail folders for OrgUser {OrgUserId}", orgUserId);
                _telemetry.TrackException(ex, new Dictionary<string, string> { { "OrgUserId", orgUserId } });
                throw;
            }
        }
    }
}