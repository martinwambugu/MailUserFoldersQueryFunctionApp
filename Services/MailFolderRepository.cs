using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using MailUserFoldersQueryFunctionApp.Interfaces;
using MailUserFoldersQueryFunctionApp.Models;
using Microsoft.Extensions.Logging;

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

        private const string SqlGetByOrgUserId = @"  
            SELECT   
                id,  
                orguserid,  
                displayname,  
                parentfolderid,  
                folderpath,  
                createdat  
            FROM mailfolders   
            WHERE orguserid = @OrgUserId  
            ORDER BY folderpath ASC";

        public MailFolderRepository(
            IDbConnectionFactory connectionFactory,
            ILogger<MailFolderRepository> logger,
            ICustomTelemetry telemetry)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
        }

        /// <inheritdoc/>  
        public async Task<IEnumerable<MailFolder>> GetByOrgUserIdAsync(
            string orgUserId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(orgUserId))
            {
                throw new ArgumentException("OrgUserId cannot be null or empty", nameof(orgUserId));
            }

            _logger.LogDebug("🔍 Fetching mail folders for OrgUser: {OrgUserId}", orgUserId);

            var operationProperties = new Dictionary<string, string>
            {
                { "Operation", nameof(GetByOrgUserIdAsync) },
                { "OrgUserId", orgUserId }
            };

            _telemetry.TrackEvent("MailFolder.Fetch.Start", operationProperties);

            var startTime = DateTime.UtcNow;

            // ✅ Use async connection creation with cancellation token  
            using var conn = await _connectionFactory.CreateConnectionAsync(cancellationToken);

            try
            {
                var command = new CommandDefinition(
                    SqlGetByOrgUserId,
                    new { OrgUserId = orgUserId },
                    cancellationToken: cancellationToken);

                var folders = await conn.QueryAsync<MailFolder>(command);
                var folderList = folders?.ToList() ?? new List<MailFolder>();

                var duration = DateTime.UtcNow - startTime;

                operationProperties["FolderCount"] = folderList.Count.ToString();
                operationProperties["DurationMs"] = duration.TotalMilliseconds.ToString("F0");
                operationProperties["Status"] = "Success";

                _telemetry.TrackEvent("MailFolder.Fetch.Success", operationProperties);
                _telemetry.TrackMetric("MailFolder.Fetch.Duration", duration.TotalMilliseconds, operationProperties);
                _telemetry.TrackMetric("MailFolder.Count", folderList.Count, operationProperties);

                _logger.LogInformation(
                    "✅ Fetched {Count} mail folders for OrgUser {OrgUserId} in {Duration}ms",
                    folderList.Count,
                    orgUserId,
                    duration.TotalMilliseconds);

                return folderList;
            }
            catch (OperationCanceledException ex)
            {
                var duration = DateTime.UtcNow - startTime;
                _logger.LogWarning(ex, "⚠️ Mail folder fetch cancelled after {Duration}ms", duration.TotalMilliseconds);

                operationProperties["Status"] = "Cancelled";
                operationProperties["DurationMs"] = duration.TotalMilliseconds.ToString("F0");
                _telemetry.TrackException(ex, operationProperties);

                throw;
            }
            catch (Exception ex)
            {
                var duration = DateTime.UtcNow - startTime;
                _logger.LogError(
                    ex,
                    "❌ Error fetching mail folders for OrgUser {OrgUserId} after {Duration}ms",
                    orgUserId,
                    duration.TotalMilliseconds);

                operationProperties["Status"] = "Failed";
                operationProperties["ErrorType"] = ex.GetType().Name;
                operationProperties["DurationMs"] = duration.TotalMilliseconds.ToString("F0");
                _telemetry.TrackException(ex, operationProperties);

                throw;
            }
        }
    }
}