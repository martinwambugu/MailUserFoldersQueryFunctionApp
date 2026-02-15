using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using MailUserFoldersQueryFunctionApp.Interfaces;
using MailUserFoldersQueryFunctionApp.Models;
using Microsoft.Extensions.Logging;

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

        private const string SqlGetById = @"  
            SELECT   
                id,  
                userprincipalname,  
                displayname,  
                mail,  
                jobtitle,  
                department,  
                mobilephone,  
                createdat,  
                isjournalingactivated  
            FROM orguser   
            WHERE id = @UserId";

        public OrgUserRepository(
            IDbConnectionFactory connectionFactory,
            ILogger<OrgUserRepository> logger,
            ICustomTelemetry telemetry)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
        }

        /// <inheritdoc/>  
        public async Task<OrgUser?> GetByIdAsync(string userId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("User ID cannot be null or empty", nameof(userId));
            }

            _logger.LogDebug("🔍 Fetching OrgUser with ID: {UserId}", userId);

            var operationProperties = new Dictionary<string, string>
            {
                { "Operation", nameof(GetByIdAsync) },
                { "UserId", userId }
            };

            _telemetry.TrackEvent("OrgUser.Fetch.Start", operationProperties);

            var startTime = DateTime.UtcNow;

            // ✅ Use async connection creation with cancellation token  
            using var conn = await _connectionFactory.CreateConnectionAsync(cancellationToken);

            try
            {
                var command = new CommandDefinition(
                    SqlGetById,
                    new { UserId = userId },
                    cancellationToken: cancellationToken);

                var user = await conn.QuerySingleOrDefaultAsync<OrgUser>(command);

                var duration = DateTime.UtcNow - startTime;

                operationProperties["Found"] = (user != null).ToString();
                operationProperties["DurationMs"] = duration.TotalMilliseconds.ToString("F0");
                operationProperties["Status"] = "Success";

                _telemetry.TrackEvent("OrgUser.Fetch.Success", operationProperties);
                _telemetry.TrackMetric("OrgUser.Fetch.Duration", duration.TotalMilliseconds, operationProperties);

                if (user != null)
                {
                    _logger.LogInformation(
                        "✅ Found OrgUser {UserId} ({DisplayName}) in {Duration}ms",
                        userId,
                        user.DisplayName,
                        duration.TotalMilliseconds);
                }
                else
                {
                    _logger.LogWarning("⚠️ OrgUser {UserId} not found in {Duration}ms", userId, duration.TotalMilliseconds);
                }

                return user;
            }
            catch (OperationCanceledException ex)
            {
                var duration = DateTime.UtcNow - startTime;
                _logger.LogWarning(ex, "⚠️ OrgUser fetch cancelled after {Duration}ms", duration.TotalMilliseconds);

                operationProperties["Status"] = "Cancelled";
                operationProperties["DurationMs"] = duration.TotalMilliseconds.ToString("F0");
                _telemetry.TrackException(ex, operationProperties);

                throw;
            }
            catch (Exception ex)
            {
                var duration = DateTime.UtcNow - startTime;
                _logger.LogError(ex, "❌ Error fetching OrgUser {UserId} after {Duration}ms", userId, duration.TotalMilliseconds);

                operationProperties["Status"] = "Failed";
                operationProperties["ErrorType"] = ex.GetType().Name;
                operationProperties["DurationMs"] = duration.TotalMilliseconds.ToString("F0");
                _telemetry.TrackException(ex, operationProperties);

                throw;
            }
        }
    }
}