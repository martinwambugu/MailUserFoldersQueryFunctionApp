using MailUserFoldersQueryFunctionApp.Infrastructure;
using MailUserFoldersQueryFunctionApp.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Attributes;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace MailUserFoldersQueryFunctionApp.Functions
{
    /// <summary>
    /// Health check endpoint for monitoring and orchestration. Exposed in Swagger for testing.
    /// </summary>
    public class HealthCheckFunction : BaseFunction
    {
        private readonly IDbConnectionFactory _dbFactory;

        public HealthCheckFunction(
            IDbConnectionFactory dbFactory,
            ILogger<HealthCheckFunction> logger,
            ICustomTelemetry telemetry)
            : base(logger, telemetry)
        {
            _dbFactory = dbFactory ?? throw new ArgumentNullException(nameof(dbFactory));
        }

        [Function("HealthCheck")]
        [OpenApiOperation(
            operationId: "HealthCheck",
            tags: new[] { "Health" },
            Summary = "Health check",
            Description = "Returns service and dependency health (e.g. PostgreSQL). Use for monitoring and load balancer probes.")]
        [OpenApiResponseWithBody(
            statusCode: HttpStatusCode.OK,
            contentType: "application/json",
            bodyType: typeof(Dictionary<string, object>),
            Description = "Service is healthy")]
        [OpenApiResponseWithBody(
            statusCode: HttpStatusCode.ServiceUnavailable,
            contentType: "application/json",
            bodyType: typeof(Dictionary<string, object>),
            Description = "Service is degraded or unhealthy")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "HealthCheck")] HttpRequestData req,
            CancellationToken cancellationToken)
        {
            LogStart(nameof(HealthCheckFunction));

            var health = new Dictionary<string, object>
            {
                { "status", "healthy" },
                { "timestamp", DateTime.UtcNow },
                { "checks", new Dictionary<string, string>() }
            };

            var checks = (Dictionary<string, string>)health["checks"];

            try
            {
                using var conn = await _dbFactory.CreateConnectionAsync(cancellationToken);
                checks["Database"] = "Healthy";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PostgreSQL health check failed");
                checks["Database"] = $"Unhealthy: {ex.Message}";
                health["status"] = "Unhealthy";
            }

            var statusCode = health["status"].ToString() == "healthy" ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable;

            var response = req.CreateResponse(statusCode);
            await response.WriteAsJsonAsync(health, cancellationToken);

            LogEnd(nameof(HealthCheckFunction), health);

            return response;
        }
    }
}
